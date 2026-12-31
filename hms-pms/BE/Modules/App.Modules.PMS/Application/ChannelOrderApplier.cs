using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Modules.Category.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelOrderApplier"/>. Ghi đặt phòng CHỈ qua cổng; ghi hộp thư sau khi cổng trả về, mỗi lần đọc lại dòng.</summary>
public sealed class ChannelOrderApplier : IChannelOrderApplier
{
    private const int BatchSize = 200;

    private readonly ILogger<ChannelOrderApplier> _logger;
    private readonly IChannelOrderRepository _orders;
    private readonly IChannelOrderEventRepository _events;
    private readonly IChannelConnectionRepository _connections;
    private readonly IChannelRoomMapRepository _maps;
    private readonly INationalityRepository _nationalities;
    private readonly IChannelReservationGateway _gateway;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly IChannelStockQueue _stockQueue;

    public ChannelOrderApplier(ILogger<ChannelOrderApplier> logger, IChannelOrderRepository orders, IChannelOrderEventRepository events, IChannelConnectionRepository connections,
        IChannelRoomMapRepository maps, INationalityRepository nationalities, IChannelReservationGateway gateway,
        IHotelRepository hotels, IHotelContext hotelContext, IChannelStockQueue stockQueue)
    {
        _stockQueue = stockQueue;
        _logger = logger;
        _orders = orders;
        _events = events;
        _connections = connections;
        _maps = maps;
        _nationalities = nationalities;
        _gateway = gateway;
        _hotels = hotels;
        _hotelContext = hotelContext;
    }

    public async Task ApplyDueAsync(Func<CancellationToken, Task>? heartbeat, CancellationToken ct = default)
    {
        _orders.ResetTracking();
        if (!await IsOpenAsync(ct))
            return;
        var now = AppClock.Now;
        var due = (await _orders.GetAllAsync(x => x.Status == EChannelOrderStatus.Pending && (x.NextAttemptAt == null || x.NextAttemptAt <= now), ct))
            .OrderBy(x => x.ReceivedAt).ThenBy(x => x.Id).Take(BatchSize).Select(x => x.Id).ToList();
        foreach (var id in due)
        {
            try
            {
                if (heartbeat is not null)
                    await heartbeat(ct);
                // Công tắc / chế độ đổi giữa lô ⇒ dừng ngay, không ghi thêm đơn nào.
                _orders.ResetTracking();
                if (!await IsOpenAsync(ct))
                    return;
                if (await ClaimAsync(id, [EChannelOrderStatus.Pending], 0, false, ct))
                    await ApplyClaimedAsync(id, 0, null, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Không ghi nội dung đơn (dữ liệu khách — R-16-06-14); đơn còn giữ hạn, lượt sau nhận lại.
                _logger.LogError("Đơn kênh #{OrderId}: áp hỏng ({Error}) — thử lại ở lượt sau", id, ex.GetType().Name);
                _orders.ResetTracking();
            }
        }
    }

    private async Task<bool> IsOpenAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return hotel is { Status: true, ChannelSyncEnabled: true } && (await _connections.GetRowAsync(ct))?.Mode == EChannelMode.Live;
    }

    public async Task<bool> ClaimAsync(int orderId, IReadOnlyCollection<EChannelOrderStatus> from, int userId, bool resetAttempts, CancellationToken ct = default)
    {
        _orders.ResetTracking();
        var order = await _orders.FirstOrDefaultAsync(x => x.Id == orderId, false, ct);
        var now = AppClock.Now;
        // Đơn «Chờ áp» còn hạn giữ (lượt khác đang áp, hoặc đang chờ tới giờ thử lại) thì không nhận chen.
        if (order is null || !from.Contains(order.Status) || order.NextAttemptAt > now)
        {
            _orders.ResetTracking();
            return false;
        }

        order.Status = EChannelOrderStatus.Pending;
        order.NextAttemptAt = now.Add(ChannelOrderRules.ClaimDuration);
        if (resetAttempts)
            order.Attempts = 0;
        order.UpdatedDate = now;
        order.UpdatedUser = userId;
        try
        {
            await _orders.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        finally
        {
            _orders.ResetTracking();
        }
    }

    public async Task<ChannelOrderApplyResult> ApplyClaimedAsync(int orderId, int userId, string? overbookReason, CancellationToken ct = default)
    {
        _orders.ResetTracking();
        var order = (await _orders.FirstOrDefaultAsync(x => x.Id == orderId, cancellationToken: ct))!;
        var claim = (order.NextAttemptAt, order.UpdatedDate);
        ChannelReservationGatewayResult result;
        try
        {
            result = await SendAsync(order, overbookReason, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError("Đơn kênh #{OrderId}: lỗi hệ thống khi áp ({Error})", orderId, ex.GetType().Name);
            result = new ChannelReservationGatewayResult { Code = ChannelReservationGatewayCodes.SystemError, Retryable = true };
        }

        var completed = await CompleteAsync(orderId, userId, overbookReason, claim, result, ct);
        // Đơn chưa vào được đặt phòng vẫn giữ chỗ ⇒ đẩy lại các đêm của đơn (đơn đã áp thì sự kiện đặt phòng lo).
        if (completed.Status != EChannelOrderStatus.Applied)
            await _stockQueue.EnqueueOrdersAsync([orderId], ct);
        return completed;
    }

    private async Task<ChannelReservationGatewayResult> SendAsync(ChannelOrder order, string? overbookReason, CancellationToken ct)
    {
        // Đơn không đọc được / loại thông báo lạ: nội dung không tin được để tạo, sửa đặt phòng — chỉ người xử lý.
        if (order.NotificationType != EChannelNotificationType.Cancelled && ChannelOrderReasons.IsManualOnly(order.ReasonMessage))
            return Refused(ChannelOrderReasons.InvalidData, order.ReasonMessage!);
        var code = order.ChannelOrderCode;
        var found = (await _gateway.FindByOnlineCodeAsync(code, ct)).Count > 0;
        // Mã từng gắn đặt phòng mà nay không đặt phòng nào còn mang (lễ tân đổi / xoá mã, hay xử lý tay vào đơn đã kết thúc) ⇒ để người xem: không tạo đặt phòng thứ hai, không coi là đã huỷ.
        if (!found && (await _orders.GetAllAsync(x => x.ChannelOrderCode == code && x.ReservationId != null, ct)).OrderByDescending(x => x.Id).FirstOrDefault()?.ReservationId is { } linked)
            return Refused(ChannelOrderReasons.ReservationGone, ChannelOrderReasons.MsgReservationGone(await _gateway.ReferenceOfAsync(linked, ct)));

        if (order.NotificationType == EChannelNotificationType.Cancelled)
            return await _gateway.CancelAsync(order.ChannelOrderCode, order.VersionHash, ct);

        var content = ChannelOrderNormalizer.Read(order.Content);
        if (ChannelOrderRules.Invalid(order, content) is { } invalid)
            return Refused(ChannelOrderReasons.InvalidData, invalid);
        var connection = await _connections.GetRowAsync(ct);
        if (connection?.BookingStatusId is not { } statusId || connection.PartnerId is not { } partnerId || connection.PaymentId is not { } paymentId)
            return Refused(ChannelOrderReasons.MissingDefaults, ChannelOrderReasons.MsgMissingDefaults);

        var maps = (await _maps.GetAllAsync(x => x.Id > 0, ct)).GroupBy(x => x.ChannelRoomCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First().RoomTypeId, StringComparer.OrdinalIgnoreCase);
        if (content.Rooms.FirstOrDefault(x => !maps.ContainsKey(x.RoomCode)) is { } unmapped)
            return Refused(ChannelOrderReasons.MissingRoomMap, ChannelOrderReasons.MsgMissingRoomMap(unmapped.RoomName ?? unmapped.RoomCode));

        var rate = 1m;
        if (content.CurrencyCode != ChannelOrderRules.HomeCurrency)
        {
            var currency = content.CurrencyCode;
            var exchange = (await _nationalities.GetAllAsync(x => x.Currency == currency && x.Exchange > 0, ct))
                .OrderByDescending(x => x.IsUseCurrency).ThenBy(x => x.Id).Select(x => x.Exchange).FirstOrDefault();
            if (exchange is not { } value)
                return Refused(ChannelOrderReasons.MissingExchange, ChannelOrderReasons.MsgMissingExchange(currency));
            rate = value;
        }

        var rooms = new List<ChannelReservationGatewayRoom>();
        foreach (var line in content.Rooms)
        {
            var nights = new Dictionary<DateTime, decimal>();
            for (var day = order.ArrivalDate.Date; day < order.DepartureDate.Date; day = day.AddDays(1))
            {
                var price = line.Nights.FirstOrDefault(x => x.Date == DateOnly.FromDateTime(day))?.Price;
                if (price is not { } known || Math.Round(known * rate, 0, MidpointRounding.AwayFromZero) <= 0)
                    return Refused(ChannelOrderReasons.MissingPrice, ChannelOrderReasons.MsgMissingPrice(day));
                var home = Math.Round(known * rate, 0, MidpointRounding.AwayFromZero);
                if (home > ReservationRules.MaxPrice)
                    return Refused(ChannelOrderReasons.InvalidData, "Giá phòng quá lớn");
                nights[day] = home;
            }

            for (var i = 0; i < line.Quantity; i++)
                rooms.Add(new ChannelReservationGatewayRoom(maps[line.RoomCode], line.Adults, line.Children, line.Babies, nights));
        }

        var request = new ChannelReservationGatewayRequest
        {
            OnlineCode = order.ChannelOrderCode, Version = order.VersionHash, PartnerId = partnerId, PaymentId = paymentId, BookingStatusId = statusId,
            GuestName = content.GuestName, Phone = content.Phone, Email = content.Email, Note = BookingNote(order, content),
            Arrival = order.ArrivalDate, Departure = order.DepartureDate, Rooms = rooms,
            OverbookReason = overbookReason,
        };
        if (found)
            return await _gateway.ModifyAsync(request, ct);
        var created = await _gateway.CreateAsync(request, ct);
        // Người khác vừa tạo đặt phòng cùng mã (chỉ mục duy nhất) ⇒ đi đường Sửa.
        return created.Code == ChannelReservationGatewayCodes.Exists ? await _gateway.ModifyAsync(request, ct) : created;
    }

    /// <summary>Ghi chú đặt phòng khi tạo (R-16-07-11): dòng đầu nêu kênh, mã, tổng tiền; sau đó ghi chú của khách.</summary>
    public static string BookingNote(ChannelOrder order, ChannelOrderContent content)
    {
        var note = $"Kênh: {order.SourceName}; mã đơn: {order.ChannelOrderCode}; mã trên trang bán: {order.OtaReference}; tổng tiền kênh: {Amount(order.TotalAmount)} {order.CurrencyCode}";
        if (!string.IsNullOrWhiteSpace(content.Note))
            note += "\n" + content.Note;
        return note.Length <= ChannelOrderRules.BookingNoteMaxLength ? note : note[..ChannelOrderRules.BookingNoteMaxLength];
    }

    private static string Amount(decimal value) => value.ToString("#,##0.##", ViCulture);

    private static readonly System.Globalization.CultureInfo ViCulture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

    private static ChannelReservationGatewayResult Refused(string code, string message) => new() { Code = code, Message = message };

    private async Task<ChannelOrderApplyResult> CompleteAsync(int orderId, int userId, string? overbookReason, (DateTime? NextAttemptAt, DateTime? UpdatedDate) claim,
        ChannelReservationGatewayResult result, CancellationToken ct)
    {
        _orders.ResetTracking();
        var order = (await _orders.FirstOrDefaultAsync(x => x.Id == orderId, false, ct))!;
        var now = AppClock.Now;
        var nothingToCancel = result.Code == ChannelReservationGatewayCodes.NotFound && order.NotificationType == EChannelNotificationType.Cancelled;
        string action;
        string? note;

        if (order.Status == EChannelOrderStatus.Superseded)
        {
            // Lượt này ĐÃ ghi đặt phòng theo bản cũ ⇒ bản hiện hành của mã đơn phải áp lại (kể cả nó đã «Đã vào đặt phòng»).
            if (result.Ok || result.Code == ChannelReservationGatewayCodes.Partial)
                await ReapplyCurrentAsync(order.ChannelOrderCode, ct);
            // Bản mới hơn về trong lúc đang áp: giữ «đã có bản mới hơn», bản mới sẽ đưa đặt phòng về đúng.
            _orders.ResetTracking();
            return new ChannelOrderApplyResult(EChannelOrderStatus.Superseded, null, ChannelOrderReasons.MsgHandled);
        }

        // Trong lúc đang áp, đơn đã bị đưa về hàng chờ áp lại (bản cũ vừa ghi đặt phòng): không ghi đè, lượt sau áp lại.
        if (order.Status != EChannelOrderStatus.Pending || order.NextAttemptAt != claim.NextAttemptAt || order.UpdatedDate != claim.UpdatedDate)
        {
            _orders.ResetTracking();
            return new ChannelOrderApplyResult(EChannelOrderStatus.Pending, null, ChannelOrderReasons.MsgHandled);
        }

        // «Áp dù hết phòng» gặp lỗi tạm / khoá bận: không vào hàng tự thử lại (thử lại sẽ không còn quyền vượt) — trả về để người bấm lại.
        var overbookAgain = overbookReason is not null && !result.Ok && (result.Retryable || result.Code == ChannelReservationGatewayCodes.Busy);
        if (overbookAgain)
        {
            order.Status = EChannelOrderStatus.NeedAction;
            order.ReasonCode = ChannelOrderReasons.NoRooms;
            order.NextAttemptAt = null;
            action = string.Empty;
            note = null;
        }
        else if (result.Ok || nothingToCancel)
        {
            order.Status = EChannelOrderStatus.Applied;
            order.ReasonCode = null;
            order.ReasonMessage = nothingToCancel ? ChannelOrderReasons.MsgNoReservationToCancel : null;
            order.NextAttemptAt = null;
            order.ReservationId = result.ReservationId;
            order.AppliedAt = now;
            action = ChannelOrderActions.Applied;
            note = nothingToCancel ? ChannelOrderReasons.MsgNoReservationToCancel : result.BookingReference;
        }
        else if (result.Code == ChannelReservationGatewayCodes.Busy)
        {
            order.Status = EChannelOrderStatus.Pending;   // khoá bận không tính vào số lần
            order.NextAttemptAt = now.Add(ChannelOrderRules.BusyDelay);
            action = string.Empty;
            note = null;
        }
        else if (result.Retryable && ChannelOrderRules.RetryDelay(order.Attempts + 1) is { } delay)
        {
            order.Attempts++;
            order.Status = EChannelOrderStatus.Pending;
            order.NextAttemptAt = now.Add(delay);
            action = string.Empty;
            note = null;
        }
        else if (result.Retryable)
        {
            order.Attempts++;
            order.Status = EChannelOrderStatus.Failed;
            order.ReasonCode = ChannelOrderReasons.SystemError;
            order.ReasonMessage = ChannelOrderReasons.MsgSystemError;
            order.NextAttemptAt = null;
            action = ChannelOrderActions.Failed;
            note = order.ReasonMessage;
        }
        else
        {
            order.Status = EChannelOrderStatus.NeedAction;
            order.ReasonCode = result.Code;
            order.ReasonMessage = Cut(result.Message);
            order.NextAttemptAt = null;
            order.ReservationId = result.ReservationId ?? order.ReservationId;
            action = ChannelOrderActions.NeedAction;
            note = order.ReasonMessage;
        }

        order.UpdatedDate = now;
        order.UpdatedUser = userId;
        var events = result.Notes.Select(x => Event(order.Id, ChannelOrderActions.Applied, x, userId, now)).ToList();
        if (overbookReason is not null && result.Ok)
            events.Add(Event(order.Id, ChannelOrderActions.Overbook, overbookReason, userId, now));
        if (action.Length > 0)
            events.Add(Event(order.Id, action, note, userId, now));
        var snapshot = new ChannelOrderApplyResult(order.Status, order.ReasonCode, overbookAgain ? ChannelOrderReasons.MsgPressAgain : order.ReasonMessage);
        try
        {
            if (events.Count > 0)
                await _events.AddRangeAsync(events, ct);
            await _orders.SaveChangesAsync(ct);
            return snapshot;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Đơn vừa bị lượt khác đổi: hạn giữ còn đó, lượt sau áp lại — cổng không làm hai lần.
            _logger.LogWarning("Đơn kênh #{OrderId}: bị đổi trong lúc ghi kết quả", orderId);
            return new ChannelOrderApplyResult(EChannelOrderStatus.Pending, null, ChannelOrderReasons.MsgHandled);
        }
        finally
        {
            _orders.ResetTracking();
        }
    }

    private async Task ReapplyCurrentAsync(string code, CancellationToken ct)
    {
        _orders.ResetTracking();
        var current = (await _orders.GetAllAsync(x => x.ChannelOrderCode == code && x.Status != EChannelOrderStatus.Superseded, ct)).OrderByDescending(x => x.Id).FirstOrDefault();
        if (current is null || current.Status is EChannelOrderStatus.Ignored or EChannelOrderStatus.Handled or EChannelOrderStatus.TestOnly)
            return;
        var row = (await _orders.FirstOrDefaultAsync(x => x.Id == current.Id, false, ct))!;
        var now = AppClock.Now;
        row.Status = EChannelOrderStatus.Pending;
        row.ReasonCode = null;
        row.ReasonMessage = null;
        row.Attempts = 0;
        row.NextAttemptAt = null;
        row.UpdatedDate = now;
        row.UpdatedUser = 0;
        await _events.AddAsync(Event(row.Id, ChannelOrderActions.Retry, "Bản cũ vừa ghi đặt phòng nên áp lại bản mới nhất", 0, now), ct);
        await _orders.SaveChangesAsync(ct);
    }

    private static ChannelOrderEvent Event(int orderId, string action, string? note, int userId, DateTime now)
        => new() { ChannelOrderId = orderId, Action = action, Note = Cut(note), CreatedDate = now, CreatedUser = userId };

    private static string? Cut(string? text) => text is null || text.Length <= ChannelOrder.ReasonMessageMaxLength ? text : text[..ChannelOrder.ReasonMessageMaxLength];
}

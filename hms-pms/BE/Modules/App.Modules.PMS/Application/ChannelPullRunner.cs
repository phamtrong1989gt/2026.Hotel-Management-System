using System.Data;
using System.Diagnostics;
using System.Globalization;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Persistence.Base;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelPullRunner"/>.</summary>
public sealed class ChannelPullRunner : IChannelPullRunner
{
    public const string MsgBusy = "Đang kéo đơn, chờ ít giây rồi xem lại";
    public const string MsgSwitchOff = "Hotel Link đang tắt";
    public const string MsgNotConfigured = "Chưa cấu hình kết nối";
    public const string MsgKeyRejected = "Hotel Link từ chối khoá, vào Cấu hình Hotel Link kiểm tra lại kết nối";
    public const string MsgTransient = "Hotel Link chưa trả lời, hệ thống sẽ tự thử lại";
    public const string MsgSettingsChanged = "Cấu hình Hotel Link vừa đổi, lượt sau kéo lại";

    private const int MaxAcksPerRun = 100;
    private const int MaxLoggedUnknown = 5;
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);

    private readonly ILogger<ChannelPullRunner> _logger;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly IChannelConnectionRepository _connections;
    private readonly IChannelConnectionStateStore _states;
    private readonly IChannelSyncLogWriter _syncLog;
    private readonly IHotelLinkClient _link;
    private readonly ITimeSystemView _timeSystem;
    private readonly IChannelOrderRepository _orders;
    private readonly IChannelOrderEventRepository _events;
    private readonly IChannelOrderApplier _applier;
    private readonly ITransactionExecutor _transaction;
    private readonly IChannelStockQueue _stockQueue;

    public ChannelPullRunner(ILogger<ChannelPullRunner> logger, IHotelRepository hotels, IHotelContext hotelContext, IChannelConnectionRepository connections, IChannelConnectionStateStore states,
        IChannelSyncLogWriter syncLog, IHotelLinkClient link, ITimeSystemView timeSystem, IChannelOrderRepository orders, IChannelOrderEventRepository events, IChannelOrderApplier applier,
        ITransactionExecutor transaction, IChannelStockQueue stockQueue)
    {
        _stockQueue = stockQueue;
        _logger = logger;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _connections = connections;
        _states = states;
        _syncLog = syncLog;
        _link = link;
        _timeSystem = timeSystem;
        _orders = orders;
        _events = events;
        _applier = applier;
        _transaction = transaction;
    }

    /// <summary>Ảnh cấu hình của lượt kéo: đổi giữa chừng ⇒ không ghi đơn, không báo đã nhận.</summary>
    private sealed record Settings(int HotelId, bool Active, string? PropertyCode, string? AuthKey, EChannelMode Mode, int LookbackDays, int PushDays, DateTime? SwitchedAt)
    {
        public bool SameConnection(Settings other)
            => HotelId == other.HotelId && Active == other.Active && PropertyCode == other.PropertyCode && AuthKey == other.AuthKey && Mode == other.Mode;
    }

    public async Task<ChannelPullResult> RunAsync(EChannelReceivedVia via, CancellationToken ct = default)
    {
        _orders.ResetTracking();
        var settings = await ReadSettingsAsync(ct);
        if (settings is null || !settings.Active)
            return new ChannelPullResult(ChannelPullOutcome.NotReady, 0, MsgSwitchOff);
        if (string.IsNullOrWhiteSpace(settings.PropertyCode) || string.IsNullOrEmpty(settings.AuthKey) || await _states.GetAsync(ct) is not { } state)
            return new ChannelPullResult(ChannelPullOutcome.NotReady, 0, MsgNotConfigured);
        if (state.LastAuthOk == false)
            return new ChannelPullResult(ChannelPullOutcome.NotReady, 0, MsgKeyRejected);

        var lease = await _states.TryAcquirePullLeaseAsync(LeaseDuration, ct);
        if (lease is null)
            return new ChannelPullResult(ChannelPullOutcome.Busy, 0, MsgBusy);
        try
        {
            async Task Heartbeat(CancellationToken token)
            {
                if (lease is { } held)
                    lease = await _states.RenewPullLeaseAsync(held, LeaseDuration, token) ?? held;
            }

            var firstDone = state.FirstLivePullDone;
            // Vừa bật lại công tắc khi đang Chạy thật ⇒ kéo bù lại từ đầu (R-16-01-8).
            if (firstDone && settings.Mode == EChannelMode.Live && ChannelPushRules.SwitchedSince(settings.SwitchedAt, state.LastPullAt))
            {
                await _states.SetFirstLivePullDoneAsync(false, ct);
                firstDone = false;
            }

            return await PullAsync(via, settings, firstDone, state.LastPullAt, Heartbeat, ct);
        }
        finally
        {
            if (lease is { } held)
            {
                _orders.ResetTracking();
                await _states.ReleasePullLeaseAsync(held, CancellationToken.None);
            }
        }
    }

    private async Task<ChannelPullResult> PullAsync(EChannelReceivedVia via, Settings settings, bool firstLivePullDone, DateTime? lastSuccess, Func<CancellationToken, Task> heartbeat, CancellationToken ct)
    {
        var startedAt = AppClock.Now;
        var watch = Stopwatch.StartNew();
        var automatic = via != EChannelReceivedVia.Manual;
        var credential = new HotelLinkCredential(settings.HotelId, settings.PropertyCode!, settings.AuthKey!);
        // Ngày sửa đơn là giờ thật của Hotel Link ⇒ đồng hồ; ngày trả phòng là ngày lưu trú ⇒ ngày hệ thống (lessons #34).
        var today = DateOnly.FromDateTime(AppClock.Now);
        var fetch = await _link.GetBookingsAsync(credential, LookbackFrom(today, settings, lastSuccess), today.AddDays(1), HotelLinkDateFilter.LastModifiedDate, ct);
        var bookings = fetch.Data?.Bookings ?? [];
        var system = await _timeSystem.GetAsync(ct);
        var catchUp = settings.Mode == EChannelMode.Live && !firstLivePullDone && system is not null;
        if (fetch.Ok && catchUp)
        {
            var from = DateOnly.FromDateTime(system!.Date);
            var upcoming = await _link.GetBookingsAsync(credential, from, from.AddDays(settings.PushDays), HotelLinkDateFilter.CheckOut, ct);
            if (upcoming.Ok)
                bookings = [.. bookings, .. upcoming.Data?.Bookings ?? []];
            else
                fetch = upcoming;
        }

        await heartbeat(ct);
        _orders.ResetTracking();
        if (await ReadSettingsAsync(ct) is not { } current || !settings.SameConnection(current))
            return new ChannelPullResult(ChannelPullOutcome.Failed, 0, MsgSettingsChanged);

        var inbox = fetch.Ok ? await StoreAsync(bookings, via, settings.Mode, system?.Date ?? AppClock.Now.Date, ct) : new Inbox();
        // Đơn chờ thử lại không cần Hotel Link ⇒ áp cả khi lượt kéo lỗi.
        await _applier.ApplyDueAsync(heartbeat, ct);
        string? ackError = null;
        if (fetch.Ok && settings.Mode == EChannelMode.Live)
            ackError = await AcknowledgeAsync(credential, settings, inbox.FailedCodes, heartbeat, automatic, ct);

        await _stockQueue.EnqueueOrdersAsync(inbox.Holding, ct);
        _orders.ResetTracking();
        var unread = inbox.FailedCodes.Count;
        if (fetch.Ok && catchUp && unread == 0)
            await _states.SetFirstLivePullDoneAsync(true, ct);

        var message = fetch.Ok ? null : fetch.Error == HotelLinkErrorKind.TamThoi ? MsgTransient : fetch.Message;
        if (fetch.Error == HotelLinkErrorKind.XacThuc && !fetch.AccountRejected)
            await _states.SetAuthAsync(false, ct);
        var problems = new List<string>();
        var unknown = inbox.UnknownCodes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count > 0)
            problems.Add($"{unknown.Count} đơn có loại thông báo lạ: {string.Join(", ", unknown.Take(MaxLoggedUnknown))}");
        if (inbox.NoCodeKeys.Count > 0)
            problems.Add($"{inbox.NoCodeKeys.Count} đơn thiếu mã đơn hợp lệ");
        if (unread > 0)
            problems.Add($"{unread} đơn chưa ghi được, lượt sau kéo lại");
        // Còn đơn (có mã) chưa vào được hộp thư, kể cả bản tối giản = CHƯA nhận đủ đơn: lượt kéo tính là chưa đạt để lượt đẩy không tăng số phòng.
        var unreadMessage = unread > 0 ? MsgUnread(unread) : null;
        await _states.RecordPullAsync(startedAt, fetch.Ok && unread == 0, inbox.New,
            message ?? unreadMessage ?? (problems.Count > 0 ? string.Join("; ", problems) : ackError), ct);
        if (inbox.New > 0 || !fetch.Ok || problems.Count > 0)
            await _syncLog.WriteAsync(new ChannelSyncLogEntry
            {
                Operation = EChannelSyncOp.Receive,
                Result = !fetch.Ok || unread > 0 || inbox.NoCodeKeys.Count > 0 ? EChannelSyncResult.Failed : settings.Mode == EChannelMode.Test ? EChannelSyncResult.Test : EChannelSyncResult.Success,
                Scope = "Nhận đơn", ItemCount = inbox.New, ErrorCode = fetch.Error?.Code(), Message = message ?? (problems.Count > 0 ? string.Join("; ", problems) : null),
                RequestPayload = fetch.RequestPayload, ResponsePayload = fetch.ResponsePayload, DurationMs = (int)watch.ElapsedMilliseconds, Automatic = automatic,
            }, ct);

        return fetch.Ok && unread == 0
            ? new ChannelPullResult(ChannelPullOutcome.Done, inbox.New, null)
            : new ChannelPullResult(ChannelPullOutcome.Failed, fetch.Ok ? inbox.New : 0, message ?? unreadMessage ?? MsgTransient);
    }

    private static string Identity(HotelLinkBooking x)
        => string.Join('|', x.ExtBookingRef, x.CheckIn, x.CheckOut, x.Amount, x.Guests?.FirstName, x.Guests?.LastName);

    public static string MsgUnread(int count) => $"Có {count} đơn chưa đọc được, xem Nhật ký Hotel Link";

    private const int MaxLookbackDays = 60;

    /// <summary>Lùi tới mốc XA hơn giữa <c>PullLookbackDays</c> và lần kéo thành công gần nhất khi Chạy thật (trần 60 ngày).</summary>
    private static DateOnly LookbackFrom(DateOnly today, Settings settings, DateTime? lastSuccess)
    {
        var from = today.AddDays(-settings.LookbackDays);
        if (settings.Mode != EChannelMode.Live || lastSuccess is not { } last)
            return from;
        var cap = today.AddDays(-MaxLookbackDays);
        var since = DateOnly.FromDateTime(last);
        if (since < cap)
            since = cap;
        return since < from ? since : from;
    }

    private async Task<Settings?> ReadSettingsAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        if (hotel is null)
            return null;
        var row = await _connections.GetRowAsync(ct);
        string? key = null;
        if (row is { HasAuthKey: true })
        {
            try
            {
                key = await _connections.ReadAuthKeyAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Đơn kênh: không đọc được khoá đã lưu của khách sạn #{HotelId}", hotelId);
            }
        }

        return new Settings(hotelId, hotel.Status && hotel.ChannelSyncEnabled == true, row?.PropertyCode, key, row?.Mode ?? EChannelMode.Test, row?.PullLookbackDays ?? 3, row?.PushDays ?? 365, hotel.ChannelSyncChangedAt);
    }

    private sealed class Inbox
    {
        public int New { get; set; }

        /// <summary>Đơn thiếu mã, tính một lần dù lượt đầu Chạy thật đọc hai danh sách.</summary>
        public HashSet<string> NoCodeKeys { get; } = [];

        public List<string> UnknownCodes { get; } = [];

        /// <summary>Đơn đổi việc giữ chỗ mà bộ áp đơn không chạm tới: vào thẳng «Cần xử lý», hay bị bản sau thay.</summary>
        public HashSet<int> Holding { get; } = [];

        /// <summary>Mã đơn có bản ghi hỏng trong lượt này — chưa được báo «đã nhận».</summary>
        public HashSet<string> FailedCodes { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Ghi hộp thư. Đơn huỷ xếp cuối (R-16-06-10); một đơn hỏng không hỏng cả lượt (R-16-06-6).</summary>
    private async Task<Inbox> StoreAsync(IReadOnlyList<HotelLinkBooking> bookings, EChannelReceivedVia via, EChannelMode mode, DateTime today, CancellationToken ct)
    {
        var inbox = new Inbox();
        var accepted = new List<ChannelOrderNormalized>();
        var strange = new List<HotelLinkBooking>();

        void Read(HotelLinkBooking booking, EChannelNotificationType type, string? unknownType)
        {
            var code = booking.BookingId!.Trim();
            try
            {
                var order = ChannelOrderNormalizer.Normalize(booking, type, today) with { Source = booking };
                if (unknownType is not null)
                    order = order with { InvalidReason = unknownType, Manual = true, VersionHash = ChannelOrderNormalizer.Hash("LOAI_LA|" + order.VersionHash) };
                accepted.Add(order);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError("Đơn kênh {Code}: không đọc được ({Error})", code, ex.GetType().Name);
                accepted.Add(ChannelOrderNormalizer.Unreadable(booking, type, today));
            }
        }

        foreach (var booking in bookings.Where(x => x is not null).OrderBy(x => ChannelOrderNormalizer.TypeOf(x.NotificationType) == EChannelNotificationType.Cancelled ? 1 : 0))
        {
            var code = booking.BookingId?.Trim();
            // Không có mã đơn thì không ghi vào đâu được: chỉ ghi Nhật ký, không làm hỏng lượt kéo.
            if (string.IsNullOrEmpty(code) || code.Length > ChannelOrder.CodeMaxLength)
            {
                inbox.NoCodeKeys.Add(Identity(booking));
                continue;
            }

            if (ChannelOrderNormalizer.TypeOf(booking.NotificationType) is not { } type)
            {
                inbox.UnknownCodes.Add(code);
                strange.Add(booking);
                continue;
            }

            Read(booking, type, null);
        }

        // Loại thông báo lạ của mã CHƯA có đơn ⇒ một dòng «Cần xử lý» (đọc như đơn Mới, phòng giữ chỗ); mã đã có thì chỉ ghi Nhật ký.
        foreach (var booking in strange)
        {
            var code = booking.BookingId!.Trim();
            if (!accepted.Exists(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase) && !x.Manual)
                && !await _orders.AnyAsync(x => x.ChannelOrderCode == code, cancellationToken: ct))
                Read(booking, EChannelNotificationType.New, ChannelOrderReasons.MsgUnknownType(booking.NotificationType));
        }

        // Cùng mã + cùng nội dung trong một lượt (lượt đầu Chạy thật đọc hai danh sách) chỉ giữ lần CUỐI.
        accepted = [.. accepted.Select((order, index) => (order, index)).GroupBy(x => (x.order.Code.ToUpperInvariant(), x.order.VersionHash))
            .Select(g => g.Last()).OrderBy(x => x.index).Select(x => x.order)];

        // Một lượt có thể trả CẢ LỊCH SỬ của một đơn: chỉ bản CUỐI (Huỷ đứng cuối) được làm bản hiện hành.
        foreach (var versions in accepted.GroupBy(x => x.Code, StringComparer.OrdinalIgnoreCase))
        {
            var list = versions.ToList();
            for (var i = 0; i < list.Count; i++)
            {
                var order = list[i];
                var last = i == list.Count - 1;
                // Bản đầy đủ không ghi được ⇒ thử MỘT bản tối giản để người thấy; vẫn không được thì lượt này hỏng, lượt sau kéo lại.
                if (!await TryStoreAsync(order, via, mode, last, inbox, ct)
                    && (order.InvalidReason == ChannelOrderReasons.MsgUnreadable
                        || !await TryStoreUnreadableAsync(order, via, mode, last, inbox, today, ct)))
                    inbox.FailedCodes.Add(order.Code);
            }
        }

        return inbox;
    }

    /// <summary>Ghi một phiên bản trong giao dịch riêng; hỏng thì ghi log và trả false để đơn khác vẫn vào.</summary>
    private async Task<bool> TryStoreAsync(ChannelOrderNormalized order, EChannelReceivedVia via, EChannelMode mode, bool last, Inbox inbox, CancellationToken ct)
    {
        try
        {
            var added = false;
            await _transaction.ExecuteInTransactionAsync(async () => added = await StoreOneAsync(order, via, mode, last, inbox.Holding, ct), IsolationLevel.ReadCommitted, ct);
            if (added)
                inbox.New++;
            return true;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            _orders.ResetTracking();   // lượt khác vừa ghi đúng phiên bản này
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError("Đơn kênh {Code}: không ghi được vào hộp thư ({Error})", order.Code, ex.GetType().Name);
            _orders.ResetTracking();
            return false;
        }
    }

    /// <summary>Ghi bản tối giản thay cho <paramref name="order"/>. Đúng nội dung đó đã có trong hộp thư ⇒ chỉ là trục trặc lúc ghi: không thêm bản hỏng đè lên đơn đã xử lý, lượt sau kéo lại.</summary>
    private async Task<bool> TryStoreUnreadableAsync(ChannelOrderNormalized order, EChannelReceivedVia via, EChannelMode mode, bool last, Inbox inbox, DateTime today, CancellationToken ct)
    {
        var (code, hash) = (order.Code, order.VersionHash);
        try
        {
            if (await _orders.AnyAsync(x => x.ChannelOrderCode == code && x.VersionHash == hash, cancellationToken: ct))
                return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError("Đơn kênh {Code}: không đọc được hộp thư ({Error})", code, ex.GetType().Name);
            return false;
        }

        return await TryStoreAsync(ChannelOrderNormalizer.Unreadable(order.Source!, order.Type, today), via, mode, last, inbox, ct);
    }

    /// <summary>
    /// «Bản hiện hành» của một mã = dòng Id lớn nhất khác «Đã có bản mới hơn». Nội dung giống bản hiện hành ⇒ bỏ qua. Khách sửa quay lại nội dung CŨ ⇒ thêm dòng mới,
    /// mã băm thêm muối là Id lớn nhất đang có (chỉ mục duy nhất theo mã băm, không đổi bảng).
    /// </summary>
    private async Task<bool> StoreOneAsync(ChannelOrderNormalized order, EChannelReceivedVia via, EChannelMode mode, bool last, HashSet<int> holding, CancellationToken ct)
    {
        _orders.ResetTracking();
        var now = AppClock.Now;
        var code = order.Code;
        var rows = (await _orders.GetAllAsync(x => x.ChannelOrderCode == code, ct)).OrderBy(x => x.Id).ToList();
        var current = rows.LastOrDefault(x => x.Status != EChannelOrderStatus.Superseded);
        var same = current is not null && (current.VersionHash == order.VersionHash
            || current.VersionHash == Salted(order.VersionHash, rows.Where(x => x.Id < current.Id).Select(x => x.Id).DefaultIfEmpty(0).Max()));
        if (same)
        {
            // Đơn «Chạy thử» gặp lại sau khi chuyển Chạy thật ⇒ về Chờ áp (R-16-06-7).
            if (!last || current!.Status != EChannelOrderStatus.TestOnly || mode != EChannelMode.Live)
            {
                _orders.ResetTracking();
                return false;
            }

            var existing = (await _orders.FirstOrDefaultAsync(x => x.Id == current.Id, false, ct))!;
            Start(existing, order);
            if (!order.Manual)
                AskPerson(existing, rows.Where(x => x.Id < existing.Id));
            existing.AckState = EChannelAckState.Waiting;
            existing.UpdatedDate = now;
            existing.UpdatedUser = 0;
            await _events.AddAsync(Event(existing.Id, ChannelOrderActions.Received, "Chuyển từ Chạy thử sang Chạy thật", now), ct);
            if (existing.Status == EChannelOrderStatus.NeedAction)
                await _events.AddAsync(Event(existing.Id, ChannelOrderActions.NeedAction, existing.ReasonMessage, now), ct);
            await SupersedeAsync(existing, now, holding, ct);
            if (existing.Status == EChannelOrderStatus.NeedAction)
                holding.Add(existing.Id);
            await _orders.SaveChangesAsync(ct);
            _orders.ResetTracking();
            return true;
        }

        var seen = rows.Any(x => x.VersionHash == order.VersionHash);
        // «New» đứng cuối mà đơn đang là Huỷ = trang bán mở lại ⇒ phiên bản mới để người xem. Còn lại «New» về sau bản Sửa / Huỷ là bản cũ về muộn (R-16-06-10).
        var reopened = last && order.Type == EChannelNotificationType.New && current?.NotificationType == EChannelNotificationType.Cancelled;
        var stale = !reopened && order.Type == EChannelNotificationType.New && rows.Any(x => x.NotificationType != EChannelNotificationType.New);
        if (seen && (!last || stale))
        {
            _orders.ResetTracking();
            return false;
        }

        var row = new ChannelOrder
        {
            ChannelOrderCode = code, OtaReference = order.OtaReference, SourceName = order.SourceName, NotificationType = order.Type,
            VersionHash = seen ? Salted(order.VersionHash, rows[^1].Id) : order.VersionHash,
            GuestName = order.Content.GuestName, ArrivalDate = order.ArrivalDate, DepartureDate = order.DepartureDate, RoomCount = order.RoomCount, RoomsText = order.RoomsText,
            TotalAmount = order.TotalAmount, CurrencyCode = order.Content.CurrencyCode, Content = order.ContentJson, ReceivedAt = now, ReceivedVia = via, CreatedDate = now, CreatedUser = 0,
        };
        if (stale || !last)
        {
            row.Status = EChannelOrderStatus.Superseded;
            row.AckState = EChannelAckState.NotNeeded;
        }
        else if (mode == EChannelMode.Test)
        {
            row.Status = EChannelOrderStatus.TestOnly;
            row.AckState = EChannelAckState.NotNeeded;
        }
        else
        {
            Start(row, order);
            if (!order.Manual)
                AskPerson(row, rows);
        }

        // Bản tối giản thay một bản đang giữ chỗ thì mang theo phòng và ngày của bản đó: không nhả chỗ chỉ vì không đọc được bản mới.
        if (order.InvalidReason == ChannelOrderReasons.MsgUnreadable
            && current is { Status: EChannelOrderStatus.Pending or EChannelOrderStatus.NeedAction or EChannelOrderStatus.Failed, NotificationType: not EChannelNotificationType.Cancelled })
        {
            (row.Content, row.ArrivalDate, row.DepartureDate, row.RoomCount, row.RoomsText) = (current.Content, current.ArrivalDate, current.DepartureDate, current.RoomCount, current.RoomsText);
            (row.GuestName, row.TotalAmount, row.CurrencyCode, row.SourceName, row.OtaReference) = (current.GuestName, current.TotalAmount, current.CurrencyCode, current.SourceName, current.OtaReference);
        }

        await _orders.AddAsync(row, ct);
        await _orders.SaveChangesAsync(ct);
        await _events.AddAsync(Event(row.Id, ChannelOrderActions.Received, via.ToDisplayName(), now), ct);
        if (row.Status == EChannelOrderStatus.NeedAction)
            await _events.AddAsync(Event(row.Id, ChannelOrderActions.NeedAction, row.ReasonMessage, now), ct);
        var counted = !stale && last;
        if (row.Status == EChannelOrderStatus.NeedAction)
            holding.Add(row.Id);
        if (counted)
            await SupersedeAsync(row, now, holding, ct);
        await _events.SaveChangesAsync(ct);
        _orders.ResetTracking();
        return counted;
    }

    /// <summary>
    /// Bản không được tự áp: kênh sửa đơn đã «Bỏ qua», hoặc gửi lại đơn đã huỷ. Xét theo dòng «thật» gần nhất (bỏ qua dòng Chạy thử và dòng đã bị thay). Bản Huỷ luôn áp như thường.
    /// </summary>
    private static void AskPerson(ChannelOrder row, IEnumerable<ChannelOrder> earlier)
    {
        // Bản không đọc được còn chờ người thì chưa phải là quyết định: xét tiếp dòng trước nó, kẻo đơn đã «Bỏ qua» tự áp lại.
        var real = earlier.LastOrDefault(x => x.Status is not (EChannelOrderStatus.Superseded or EChannelOrderStatus.TestOnly)
            && !(x.Status == EChannelOrderStatus.NeedAction && ChannelOrderReasons.IsManualOnly(x.ReasonMessage)));
        if (real is null || row.NotificationType == EChannelNotificationType.Cancelled)
            return;
        var ignored = row.NotificationType == EChannelNotificationType.Modified && (real.Status == EChannelOrderStatus.Ignored || real.ReasonCode == ChannelOrderReasons.IgnoredBefore);
        var reopened = (row.NotificationType == EChannelNotificationType.New && real.NotificationType == EChannelNotificationType.Cancelled)
            || (real.NotificationType == EChannelNotificationType.New && real.ReasonCode == ChannelOrderReasons.Cancelled);
        if (!ignored && !reopened)
            return;
        row.Status = EChannelOrderStatus.NeedAction;
        row.ReasonCode = ignored ? ChannelOrderReasons.IgnoredBefore : ChannelOrderReasons.Cancelled;
        row.ReasonMessage = ignored ? ChannelOrderReasons.MsgIgnoredBefore : ChannelOrderReasons.MsgReopened;
    }

    private static string Salted(string hash, int salt) => ChannelOrderNormalizer.Hash(hash + "|" + salt.ToString(CultureInfo.InvariantCulture));

    private static void Start(ChannelOrder row, ChannelOrderNormalized order)
    {
        var invalidReason = order.InvalidReason;
        var invalid = invalidReason is not null && (order.Manual || row.NotificationType != EChannelNotificationType.Cancelled);
        row.Status = invalid ? EChannelOrderStatus.NeedAction : EChannelOrderStatus.Pending;
        row.ReasonCode = invalid ? ChannelOrderReasons.InvalidData : null;
        row.ReasonMessage = invalid ? invalidReason : null;
        row.NextAttemptAt = null;
    }

    /// <summary>Phiên bản cũ chưa áp của cùng đơn ⇒ «Đã có bản mới hơn» (R-16-06-10).</summary>
    private async Task SupersedeAsync(ChannelOrder newest, DateTime now, HashSet<int> holding, CancellationToken ct)
    {
        // Bản Chạy thử chỉ thay bản Chạy thử — không được che đơn thật còn vướng.
        var testOnly = newest.Status == EChannelOrderStatus.TestOnly;
        var older = await _orders.GetAllAsync(x => x.ChannelOrderCode == newest.ChannelOrderCode && x.Id != newest.Id
            && (x.Status == EChannelOrderStatus.TestOnly || (!testOnly && (x.Status == EChannelOrderStatus.Pending || x.Status == EChannelOrderStatus.NeedAction || x.Status == EChannelOrderStatus.Failed))), ct);
        foreach (var id in older.Select(x => x.Id).ToList())
        {
            var row = await _orders.FirstOrDefaultAsync(x => x.Id == id, false, ct);
            if (row is null)
                continue;
            if (row.Status != EChannelOrderStatus.TestOnly)
                holding.Add(row.Id);
            row.Status = EChannelOrderStatus.Superseded;
            row.NextAttemptAt = null;
            if (row.AckState == EChannelAckState.Waiting)
                row.AckState = EChannelAckState.NotNeeded;
            row.UpdatedDate = now;
            row.UpdatedUser = 0;
            await _events.AddAsync(Event(row.Id, ChannelOrderActions.Superseded, null, now), ct);
        }
    }

    /// <summary>Báo «đã nhận» từng mã đơn (R-16-06-8, -9). Trả câu lỗi nếu còn đơn chưa báo được.</summary>
    private async Task<string?> AcknowledgeAsync(HotelLinkCredential credential, Settings settings, IReadOnlySet<string> failedCodes, Func<CancellationToken, Task> heartbeat, bool automatic, CancellationToken ct)
    {
        _orders.ResetTracking();
        var waiting = await _orders.GetAllAsync(x => x.AckState == EChannelAckState.Waiting && x.Status != EChannelOrderStatus.TestOnly && x.Status != EChannelOrderStatus.Superseded, ct);
        var codes = waiting.GroupBy(x => x.ChannelOrderCode).Where(g => !failedCodes.Contains(g.Key) && !g.Any(ChannelOrderRules.HoldsAck))
            .OrderBy(g => g.Min(x => x.Id)).Select(g => g.Key).Take(MaxAcksPerRun).ToList();
        if (codes.Count == 0)
            return null;

        var watch = Stopwatch.StartNew();
        var sent = 0;
        var failed = 0;
        HotelLinkResult<HotelLinkNothing>? error = null;
        foreach (var code in codes)
        {
            await heartbeat(ct);
            _orders.ResetTracking();
            if (await ReadSettingsAsync(ct) is not { } current || !settings.SameConnection(current))
                return MsgSettingsChanged;
            var reply = await _link.ReadNotificationAsync(credential, [code], ct);
            if (!reply.Ok)
            {
                failed++;
                error = reply;
                if (reply.Error == HotelLinkErrorKind.XacThuc)
                {
                    if (!reply.AccountRejected)
                        await _states.SetAuthAsync(false, ct);
                    break;
                }

                continue;
            }

            sent++;
            _orders.ResetTracking();
            var now = AppClock.Now;
            var ids = (await _orders.GetAllAsync(x => x.ChannelOrderCode == code && x.AckState == EChannelAckState.Waiting && x.Status != EChannelOrderStatus.TestOnly, ct)).Select(x => x.Id).ToList();
            try
            {
                foreach (var id in ids)
                {
                    var row = (await _orders.FirstOrDefaultAsync(x => x.Id == id, false, ct))!;
                    row.AckState = EChannelAckState.Acked;
                    row.AckedAt = now;
                    row.UpdatedDate = now;
                    row.UpdatedUser = 0;
                    await _events.AddAsync(Event(id, ChannelOrderActions.Acked, null, now), ct);
                }

                await _orders.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning("Đơn kênh {Code}: đơn bị đổi lúc ghi «đã báo» — lượt sau báo lại", code);
            }
        }

        _orders.ResetTracking();
        await _syncLog.WriteAsync(new ChannelSyncLogEntry
        {
            Operation = EChannelSyncOp.Ack, Result = failed == 0 ? EChannelSyncResult.Success : EChannelSyncResult.Failed, Scope = $"Báo đã nhận {codes.Count} đơn", ItemCount = sent,
            ErrorCode = error?.Error?.Code(), Message = error?.Message, RequestPayload = error?.RequestPayload, ResponsePayload = error?.ResponsePayload,
            DurationMs = (int)watch.ElapsedMilliseconds, Automatic = automatic,
        }, ct);
        return failed == 0 ? null : $"{failed} đơn chưa báo «đã nhận» được, lượt sau báo lại";
    }

    private static ChannelOrderEvent Event(int orderId, string action, string? note, DateTime now)
        => new() { ChannelOrderId = orderId, Action = action, Note = note, CreatedDate = now, CreatedUser = 0 };
}

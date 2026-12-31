using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelReservationGateway"/>. KHÔNG ghi bảng đặt phòng: chỉ đọc hiện trạng, tính chênh lệch rồi gọi Tạo đơn / Sửa đơn / Thêm phòng / Sửa phòng-đơn / Sửa giá / Huỷ.
/// <para>[Rule] <c>RequestId</c> mỗi bước = băm (mã đơn, phiên bản, bước, dấu phiên bản của dữ liệu đang sửa). Thử lại sau khi đã ghi ⇒ chênh lệch không còn ⇒ không làm hai lần; hỏng giữa chừng ⇒
/// <c>MOT_PHAN</c>, lượt sau đi tiếp phần còn lại.</para>
/// </summary>
public sealed class ChannelReservationGateway : IChannelReservationGateway
{
    public const string ManualPriceReason = "Giá từ kênh";
    public const string CancelReason = "Huỷ theo đơn của kênh bán";
    public const string DefaultGuestName = "Khách từ kênh";

    private static readonly string[] _defaultFields = ["PartnerId", "PartnerGroupId", "PaymentId", "BookingStatusId"];

    private readonly ILogger<ChannelReservationGateway> _logger;
    private readonly IReservationService _service;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IChannelOrderRepository _orders;
    private readonly ITimeSystemView _timeSystem;
    private readonly IRoomRepository _physicalRooms;
    private readonly IRoomTypeRepository _roomTypes;

    public ChannelReservationGateway(ILogger<ChannelReservationGateway> logger, IReservationService service, IReservationRepository reservations, IReservationRoomRepository rooms,
        IReservationRoomPriceRepository prices, IChannelOrderRepository orders, ITimeSystemView timeSystem,
        IRoomRepository physicalRooms, IRoomTypeRepository roomTypes)
    {
        _logger = logger;
        _service = service;
        _reservations = reservations;
        _rooms = rooms;
        _prices = prices;
        _orders = orders;
        _timeSystem = timeSystem;
        _physicalRooms = physicalRooms;
        _roomTypes = roomTypes;
    }

    private IChannelReservationCommands Commands => (IChannelReservationCommands)_service;

    public async Task<List<ChannelReservationGatewayReference>> FindByOnlineCodeAsync(string onlineCode, CancellationToken ct = default)
    {
        _orders.ResetTracking();
        return (await _reservations.GetAllAsync(x => x.OnlineCode == onlineCode, ct))
            .OrderBy(x => x.Id).Select(x => new ChannelReservationGatewayReference(x.Id, x.BookingReference)).ToList();
    }

    public async Task<string?> ReferenceOfAsync(int reservationId, CancellationToken ct = default)
    {
        _orders.ResetTracking();
        return (await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct))?.BookingReference;
    }

    public async Task<ChannelReservationGatewayResult> CreateAsync(ChannelReservationGatewayRequest request, CancellationToken ct = default)
    {
        var found = await FindByOnlineCodeAsync(request.OnlineCode, ct);
        if (found.Count > 0)
            return Result(ChannelReservationGatewayCodes.Exists, $"Đặt phòng {found[0].BookingReference} đã mang mã này", found[0]);
        if (request.Rooms.Count == 0)
            return Result(ChannelReservationGatewayCodes.InvalidData, "Đơn không có dòng phòng");
        if (ReservationRules.StayTooLong(request.Arrival, request.Departure))
            return Result(ChannelReservationGatewayCodes.OverLimit, ReservationRules.MsgStayTooLong);
        if (await _timeSystem.GetAsync(ct) is { } clock && request.Arrival.Date < clock.Date.Date)
            return Result(ChannelReservationGatewayCodes.PastArrival, ChannelOrderReasons.MsgPastArrival);

        var groups = request.Rooms.GroupBy(x => (x.RoomTypeId, x.Adults, x.Children, x.Babies, Prices: PriceKey(x.Nights))).ToList();
        var command = new CreateReservationCommand
        {
            PartnerId = request.PartnerId, PaymentId = request.PaymentId, BookingStatusId = request.BookingStatusId,
            OrdererFullName = OrdererName(request.GuestName), OrdererPhone = Phone(request.Phone), OrdererEmail = Email(request.Email),
            OnlineCode = request.OnlineCode, RentalType = ERentalType.Day, CheckInTime = request.Arrival.Date, CheckOutTime = request.Departure.Date,
            AutoMoveToMain = false, IsHold = false, Note = request.Note,
            RequestId = RequestId(request.OnlineCode, request.Version, "create"),
            Lines = groups.Select(g => new CreateReservationRoomLine
            {
                RoomTypeId = g.Key.RoomTypeId, Count = g.Count(), Adults = g.Key.Adults > 0 ? g.Key.Adults : null, UseManualPrice = true, ManualPriceReason = ManualPriceReason,
                ManualPrices = g.First().Nights.OrderBy(x => x.Key).Select(x => new ReservationManualPriceItem { Date = x.Key, Price = x.Value }).ToList(),
            }).ToList(),
        };
        var channel = new ChannelReservationOverride
        {
            SkipStockCheck = request.OverbookReason is not null, OverbookReason = request.OverbookReason,
            LineGuests = groups.Select(g => (g.Key.Children, g.Key.Babies)).ToList(),
        };

        _orders.ResetTracking();
        var response = await Commands.CreateForChannelAsync(command, channel, ct);
        _orders.ResetTracking();
        if (response.Status && response.Data is not null)
            return new ChannelReservationGatewayResult { Code = ChannelReservationGatewayCodes.Ok, ReservationId = response.Data.ReservationId, BookingReference = response.Data.BookingReference };

        if (response.Data?.ResultCode == ReservationRules.CodeNoRooms && response.Data.StockShortages is { Count: > 0 } shortages)
            return Result(ChannelReservationGatewayCodes.NoRooms, ShortageMessage(shortages));
        return Failure(response, response.Data?.ResultCode);
    }

    public async Task<ChannelReservationGatewayResult> ModifyAsync(ChannelReservationGatewayRequest request, CancellationToken ct = default)
    {
        var found = await FindByOnlineCodeAsync(request.OnlineCode, ct);
        if (found.Count == 0)
            return Result(ChannelReservationGatewayCodes.NotFound, "Không có đặt phòng mang mã này");
        if (found.Count > 1)
            return Result(ChannelReservationGatewayCodes.DuplicateCode, ChannelOrderReasons.MsgDuplicateCode);
        var target = found[0];
        var rooms = await RoomsAsync(target.ReservationId, ct);
        if (rooms.Any(x => x.Status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout))
            return Result(ChannelReservationGatewayCodes.CheckedIn, ChannelOrderReasons.MsgCheckedIn(target.BookingReference), target);
        var booked = rooms.Where(x => x.Status == EReservationRoomStatus.Booked).OrderBy(x => x.Id).ToList();
        if (booked.Count == 0)
            return Result(ChannelReservationGatewayCodes.Cancelled, ChannelOrderReasons.MsgCancelled(target.BookingReference), target);
        if (await _timeSystem.GetAsync(ct) is not { } system)
            return new ChannelReservationGatewayResult { Code = ChannelReservationGatewayCodes.SystemError, Message = ReservationRules.MsgNoSystemDate, Retryable = true };
        var today = system.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (ReservationRules.StayTooLong(request.Arrival, request.Departure))
            return Result(ChannelReservationGatewayCodes.OverLimit, ReservationRules.MsgStayTooLong, target);
        // Ngày nhận đã qua mà kênh KHÔNG đổi thì vẫn sửa được (đơn đang ở); đổi về quá khứ thì để người làm tay.
        var past = request.Arrival.Date < system.Date.Date;
        if (past && !booked.Any(x => x.CheckInTime.Date == request.Arrival.Date))
            return Result(ChannelReservationGatewayCodes.PastArrival, ChannelOrderReasons.MsgPastArrival, target);

        var (matched, additions, surplus) = Match(request, booked);
        var wantedTypes = request.Rooms.Select(x => x.RoomTypeId).ToHashSet();
        var applied = 0;
        var notes = new List<string>();

        ChannelReservationGatewayResult Stop(ChannelReservationGatewayResult failed)
            => applied == 0
                ? failed with { ReservationId = target.ReservationId, BookingReference = target.BookingReference, Notes = notes }
                : failed with
                {
                    Code = failed.Retryable ? failed.Code : ChannelReservationGatewayCodes.Partial,
                    Message = $"Mới áp một phần vào đặt phòng {target.BookingReference}: {failed.Message}",
                    ReservationId = target.ReservationId, BookingReference = target.BookingReference, Notes = notes,
                };

        // 1. Người đặt.
        var header = await EditHeaderAsync(request, target.ReservationId, ct);
        if (header.Failed is not null)
            return Stop(header.Failed);
        applied += header.Changed ? 1 : 0;

        // 2. Bớt phòng cùng loại TRƯỚC (nhả chỗ cho lệnh đổi ngày); phòng của loại KHÔNG còn trong đơn huỷ SAU khi loại mới đã thêm được (hỏng thì khách không mất phòng).
        var cancelFirst = surplus.Where(x => wantedTypes.Contains(x.RoomTypeId)).ToList();
        var cancelLast = surplus.Where(x => !wantedTypes.Contains(x.RoomTypeId)).ToList();
        var first = await CancelRoomsAsync(cancelFirst, request.OnlineCode, request.Version, today, ct, notes);
        applied += first.Done;
        if (first.Failed is not null)
            return Stop(first.Failed);

        // 3. Ngày và số khách của phòng giữ lại.
        foreach (var (roomId, wanted) in matched)
        {
            var room = (await RoomsAsync(target.ReservationId, ct)).First(x => x.Id == roomId);
            var sameDates = room.CheckInTime.Date == request.Arrival.Date && room.CheckOutTime.Date == request.Departure.Date;
            var adults = wanted.Adults > 0 ? wanted.Adults : room.Adults;
            if (sameDates && room.Adults == adults && room.Childrens == wanted.Children && room.Babies == wanted.Babies)
                continue;
            var channel = new ChannelReservationOverride { NightPrices = wanted.Nights, UnassignOnConflict = true, AllowPastArrival = past };
            var assigned = room.RoomId;
            var response = await Commands.EditRoomForChannelAsync(new EditReservationRoomCommand
            {
                ReservationRoomId = room.Id, ExpectedStatus = room.Status, ExpectedUpdatedDate = room.UpdatedDate, ExpectedDate = today,
                CheckInTime = request.Arrival.Date, CheckOutTime = request.Departure.Date, RoomId = null, Adults = adults, Childrens = wanted.Children, Babies = wanted.Babies,
                IsBreakfast = room.IsBreakfast, Note = room.Note,
                RequestId = RequestId(request.OnlineCode, request.Version, $"room:{room.Id}:{Stamp(room.UpdatedDate)}"),
            }, channel, ct);
            _orders.ResetTracking();
            if (!response.Status)
                return Stop(Failure(response, response.Data?.ResultCode, channel));
            var roomName = assigned is { } physical ? await RoomCodeAsync(physical, ct) : null;
            notes.AddRange(channel.Notes.Select(x => roomName is null ? x : $"Phòng {roomName}: {x}, cần xếp lại"));
            applied++;
        }

        // 4. Thêm phòng.
        foreach (var wanted in additions)
        {
            _orders.ResetTracking();
            var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == target.ReservationId, cancellationToken: ct))!;
            var nights = wanted.Nights.OrderBy(x => x.Key).ToList();
            var channel = new ChannelReservationOverride { NightPrices = wanted.Nights, AllowPastArrival = past };
            // Khoá chống lặp mang Id phòng-đơn lớn nhất (mọi trạng thái) đọc ngay trước lệnh: lần thêm trước đó, hay lượt thử lại, không bị coi là chính lệnh này.
            var last_ = (await RoomsAsync(target.ReservationId, ct)).Max(x => x.Id);
            var response = await Commands.AddRoomForChannelAsync(new AddReservationRoomCommand
            {
                ReservationId = reservation.Id, ExpectedStatus = reservation.Status, ExpectedUpdatedDate = reservation.UpdatedDate, ExpectedDate = today,
                RoomTypeId = wanted.RoomTypeId, CheckInTime = request.Arrival.Date, CheckOutTime = request.Departure.Date,
                Adults = wanted.Adults > 0 ? wanted.Adults : null, Childrens = wanted.Children, Babies = wanted.Babies, IsBreakfast = reservation.IsBreakfast,
                UseManualPrice = true, ManualPrice = nights.Count > 0 ? nights[0].Value : 0, ManualPriceReason = ManualPriceReason,
                RequestId = RequestId(request.OnlineCode, request.Version, $"add:{wanted.RoomTypeId}:{last_}"),
            }, channel, ct);
            _orders.ResetTracking();
            if (!response.Status)
                return Stop(Failure(response, response.Data?.ResultCode, channel));
            applied++;
            notes.Add($"Đã thêm một phòng loại {await TypeNameAsync(wanted.RoomTypeId, ct)}, cần xếp phòng");
        }

        // 5. Huỷ phòng của loại đã bỏ.
        var last = await CancelRoomsAsync(cancelLast, request.OnlineCode, request.Version, today, ct, notes);
        applied += last.Done;
        if (last.Failed is not null)
            return Stop(last.Failed);

        // 6. Giá của phòng giữ lại.
        var priceFailure = await EditPricesAsync(request, target.ReservationId, matched, today, system.Date.Date, notes, ct);
        if (priceFailure.Failed is not null)
            return Stop(priceFailure.Failed);

        return new ChannelReservationGatewayResult { Code = ChannelReservationGatewayCodes.Ok, ReservationId = target.ReservationId, BookingReference = target.BookingReference, Notes = notes };
    }

    public async Task<ChannelReservationGatewayResult> CancelAsync(string onlineCode, string version, CancellationToken ct = default)
    {
        var found = await FindByOnlineCodeAsync(onlineCode, ct);
        if (found.Count == 0)
            return Result(ChannelReservationGatewayCodes.NotFound, ChannelOrderReasons.MsgNoReservationToCancel);
        if (found.Count > 1)
            return Result(ChannelReservationGatewayCodes.DuplicateCode, ChannelOrderReasons.MsgDuplicateCode);
        var target = found[0];
        var rooms = await RoomsAsync(target.ReservationId, ct);
        if (rooms.Any(x => x.Status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout))
            return Result(ChannelReservationGatewayCodes.CheckedIn, ChannelOrderReasons.MsgCheckedIn(target.BookingReference), target);
        var booked = rooms.Where(x => x.Status == EReservationRoomStatus.Booked).OrderBy(x => x.Id).ToList();
        if (booked.Count == 0)
            return Result(ChannelReservationGatewayCodes.Ok, null, target);
        if (await _timeSystem.GetAsync(ct) is not { } system)
            return new ChannelReservationGatewayResult { Code = ChannelReservationGatewayCodes.SystemError, Message = ReservationRules.MsgNoSystemDate, Retryable = true };

        var outcome = await CancelRoomsAsync(booked, onlineCode, version, system.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ct);
        if (outcome.Failed is not { } failed)
            return Result(ChannelReservationGatewayCodes.Ok, null, target);
        var code = failed.Retryable ? failed.Code : outcome.Done > 0 ? ChannelReservationGatewayCodes.Partial : failed.Code;
        return failed with
        {
            Code = code, ReservationId = target.ReservationId, BookingReference = target.BookingReference,
            Message = failed.Code == ChannelReservationGatewayCodes.BillBalance ? $"{ChannelOrderReasons.MsgBillBalance}: {failed.Message}" : failed.Message,
        };
    }

    public async Task<ChannelReservationGatewayResult> LinkAsync(string onlineCode, string version, string bookingReference, CancellationToken ct = default)
    {
        var reference = bookingReference.Trim();
        _orders.ResetTracking();
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.BookingReference == reference, cancellationToken: ct);
        if (reservation is null)
            return Result(ChannelReservationGatewayCodes.NotFound, $"Không tìm thấy đặt phòng {reference}");
        var target = new ChannelReservationGatewayReference(reservation.Id, reservation.BookingReference);
        if (!string.IsNullOrEmpty(reservation.OnlineCode))
            return string.Equals(reservation.OnlineCode, onlineCode, StringComparison.OrdinalIgnoreCase)
                ? Result(ChannelReservationGatewayCodes.Ok, null, target)
                : Result(ChannelReservationGatewayCodes.InvalidData, $"Đặt phòng {reference} đã mang mã kênh khác ({reservation.OnlineCode})");
        var other = (await FindByOnlineCodeAsync(onlineCode, ct)).FirstOrDefault();
        if (other is not null)
            return Result(ChannelReservationGatewayCodes.DuplicateCode, $"Mã đơn này đã gắn với đặt phòng {other.BookingReference}");
        // Đặt phòng đã kết thúc (Check-out / huỷ): đường Sửa đơn không nhận ⇒ chỉ nối ở hộp thư, không ghi mã.
        if (reservation.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin))
            return Result(ChannelReservationGatewayCodes.Ok, null, target) with { Notes = [$"Đặt phòng {reference} đã kết thúc nên không ghi thêm mã kênh vào đặt phòng"] };

        var command = Unchanged(reservation);
        command.OnlineCode = onlineCode;
        command.RequestId = RequestId(onlineCode, version, $"link:{reservation.Id}:{Stamp(reservation.UpdatedDate)}");
        var response = await _service.Edit(command, ct);
        _orders.ResetTracking();
        return response.Status ? Result(ChannelReservationGatewayCodes.Ok, null, target) : Failure(response, response.Data?.ResultCode);
    }

    /// <summary>
    /// Ghép dòng (R-06-04-32): theo loại phòng; trùng khít ngày (ưu tiên trùng cả số khách) rồi phần còn lại theo <c>Id</c>. Thừa bên kênh ⇒ thêm; thừa bên đặt phòng ⇒ huỷ.
    /// </summary>
    private static (List<(int RoomId, ChannelReservationGatewayRoom Wanted)> Matched, List<ChannelReservationGatewayRoom> Additions, List<ReservationRoom> Surplus) Match(
        ChannelReservationGatewayRequest request, List<ReservationRoom> booked)
    {
        var free = booked.ToList();
        var matched = new List<(int, ChannelReservationGatewayRoom)>();
        var rest = new List<ChannelReservationGatewayRoom>();
        foreach (var wanted in request.Rooms)
        {
            var exact = free.Where(x => x.RoomTypeId == wanted.RoomTypeId && x.CheckInTime.Date == request.Arrival.Date && x.CheckOutTime.Date == request.Departure.Date)
                .OrderByDescending(x => x.Adults == wanted.Adults && x.Childrens == wanted.Children && x.Babies == wanted.Babies).ThenBy(x => x.Id).FirstOrDefault();
            if (exact is null)
            {
                rest.Add(wanted);
                continue;
            }

            free.Remove(exact);
            matched.Add((exact.Id, wanted));
        }

        var additions = new List<ChannelReservationGatewayRoom>();
        foreach (var wanted in rest)
        {
            var room = free.Where(x => x.RoomTypeId == wanted.RoomTypeId).OrderBy(x => x.Id).FirstOrDefault();
            if (room is null)
            {
                additions.Add(wanted);
                continue;
            }

            free.Remove(room);
            matched.Add((room.Id, wanted));
        }

        return (matched, additions, free);
    }

    private async Task<List<ReservationRoom>> RoomsAsync(int reservationId, CancellationToken ct)
    {
        _orders.ResetTracking();
        return (await _rooms.GetAllAsync(x => x.ReservationId == reservationId, ct)).ToList();
    }

    private static UpdateReservationCommand Unchanged(Reservation reservation) => new()
    {
        ReservationId = reservation.Id, ExpectedStatus = reservation.Status, ExpectedUpdatedDate = reservation.UpdatedDate,
        OrdererFullName = reservation.OrdererFullName, OrdererPhone = reservation.OrdererPhone, OrdererEmail = reservation.OrdererEmail, OrdererCustomerId = reservation.OrdererCustomerId,
        PaymentId = reservation.PaymentId, BookingStatusId = reservation.BookingStatusId, OnlineCode = reservation.OnlineCode, IsVisitors = reservation.IsVisitors,
        BookingName = reservation.BookingName, ColorVisitors = reservation.ColorVisitors, IsBreakfast = reservation.IsBreakfast, AutoMoveToMain = reservation.AutoMoveToMain,
        HoldUntil = reservation.HoldUntil, Note = reservation.Note,
    };

    /// <summary>Sửa người đặt theo bản mới của kênh; ô kênh không gửi (hoặc không hợp lệ) thì giữ giá trị đang có.</summary>
    private async Task<(bool Changed, ChannelReservationGatewayResult? Failed)> EditHeaderAsync(ChannelReservationGatewayRequest request, int reservationId, CancellationToken ct)
    {
        _orders.ResetTracking();
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct))!;
        var name = string.IsNullOrWhiteSpace(request.GuestName) ? reservation.OrdererFullName : OrdererName(request.GuestName);
        var phone = Phone(request.Phone) ?? reservation.OrdererPhone;
        var email = Email(request.Email) ?? reservation.OrdererEmail;
        if (name == reservation.OrdererFullName && phone == reservation.OrdererPhone && email == reservation.OrdererEmail)
            return (false, null);

        var command = Unchanged(reservation);
        command.OrdererFullName = name;
        command.OrdererPhone = phone;
        command.OrdererEmail = email;
        command.RequestId = RequestId(request.OnlineCode, request.Version, $"edit:{Stamp(reservation.UpdatedDate)}");
        var response = await _service.Edit(command, ct);
        _orders.ResetTracking();
        return response.Status ? (true, null) : (false, Failure(response, response.Data?.ResultCode));
    }

    /// <summary>Huỷ từng phòng-đơn theo <c>Id</c> tăng dần, mỗi phòng một lệnh; phòng bị chặn không dừng các phòng còn lại.</summary>
    private async Task<(int Done, ChannelReservationGatewayResult? Failed)> CancelRoomsAsync(List<ReservationRoom> rooms, string onlineCode, string version, string today, CancellationToken ct, List<string>? notes = null)
    {
        var done = 0;
        ChannelReservationGatewayResult? failed = null;
        foreach (var room in rooms.OrderBy(x => x.Id))
        {
            _orders.ResetTracking();
            var response = await _service.Cancel(new CancelReservationRoomCommand
            {
                ReservationRoomId = room.Id, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = today, Reason = CancelReason,
                RequestId = RequestId(onlineCode, version, $"cancel:{room.Id}:{Stamp(room.UpdatedDate)}"),
            }, true, ct);
            _orders.ResetTracking();
            if (response.Status)
            {
                done++;
                notes?.Add(room.RoomId is { } physical
                    ? $"Đã huỷ phòng {await RoomCodeAsync(physical, ct)}"
                    : $"Đã huỷ một phòng loại {await TypeNameAsync(room.RoomTypeId, ct)}");
            }
            else
                failed ??= Failure(response, response.Data?.ResultCode);
        }

        return (done, failed);
    }

    private async Task<(bool Changed, ChannelReservationGatewayResult? Failed)> EditPricesAsync(ChannelReservationGatewayRequest request, int reservationId,
        List<(int RoomId, ChannelReservationGatewayRoom Wanted)> matched, string today, DateTime systemDate, List<string> notes, CancellationToken ct)
    {
        var rooms = (await RoomsAsync(reservationId, ct)).ToDictionary(x => x.Id);
        var ids = matched.Select(x => x.RoomId).ToList();
        var rows = (await _prices.GetAllAsync(x => ids.Contains(x.ReservationRoomId) && x.IsEffective, ct)).ToList();
        var items = new List<EditRoomPricesItem>();
        var signature = new List<string>();
        foreach (var (roomId, wanted) in matched.OrderBy(x => x.RoomId))
        {
            var room = rooms[roomId];
            var nights = rows.Where(x => x.ReservationRoomId == roomId && x.Date.Date >= systemDate && wanted.Nights.TryGetValue(x.Date.Date, out var price) && x.Price != price)
                .OrderBy(x => x.Date).Select(x => new EditRoomPricesNight { Date = x.Date.Date, Price = wanted.Nights[x.Date.Date] }).ToList();
            if (nights.Count == 0)
                continue;
            items.Add(new EditRoomPricesItem { ReservationRoomId = roomId, ExpectedStatus = room.Status, ExpectedUpdatedDate = room.UpdatedDate, Nights = nights });
            signature.Add($"{roomId}@{Stamp(room.UpdatedDate)}");
        }

        if (rows.Any(x => x.Date.Date < systemDate && matched.Any(m => m.RoomId == x.ReservationRoomId && m.Wanted.Nights.TryGetValue(x.Date.Date, out var price) && price != x.Price)))
            notes.Add("Giá của đêm đã qua giữ nguyên, sửa tay nếu cần");
        if (items.Count == 0)
            return (false, null);

        _orders.ResetTracking();
        var response = await _service.EditRoomPrices(new EditRoomPricesCommand
        {
            ReservationId = reservationId, Items = items, Reason = ManualPriceReason, ExpectedDate = today,
            RequestId = RequestId(request.OnlineCode, request.Version, "price:" + string.Join(',', signature)),
        }, ct);
        _orders.ResetTracking();
        return response.Status ? (true, null) : (false, Failure(response, response.Data?.ResultCode));
    }

    /// <summary>Đổi câu trả lời của lệnh đặt phòng sang mã của cổng. Không có mã lẫn ô ⇒ lỗi hệ thống (thử lại được).</summary>
    private async Task<string> RoomCodeAsync(int roomId, CancellationToken ct)
    {
        _orders.ResetTracking();
        return (await _physicalRooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct))?.Code ?? string.Empty;
    }

    private async Task<string> TypeNameAsync(int roomTypeId, CancellationToken ct)
    {
        _orders.ResetTracking();
        return (await _roomTypes.FirstOrDefaultAsync(x => x.Id == roomTypeId, cancellationToken: ct))?.Name ?? string.Empty;
    }

    private ChannelReservationGatewayResult Failure<T>(APIResponse<T> response, string? resultCode, ChannelReservationOverride? channel = null)
    {
        if (resultCode == ReservationRules.CodeNoRooms && channel is { Shortages.Count: > 0 })
            return Result(ChannelReservationGatewayCodes.NoRooms, ShortageMessage(channel.Shortages));
        // Mặc định của đơn kênh đã Ngừng sử dụng ⇒ «Chưa cấu hình», đổi mặc định là tự áp lại.
        if (response.Field is { } field && _defaultFields.Contains(field, StringComparer.OrdinalIgnoreCase))
            return Result(ChannelReservationGatewayCodes.MissingDefaults, ChannelOrderReasons.MsgDefaultsInactive);
        var message = string.IsNullOrWhiteSpace(response.Message) ? null : response.Message;
        ChannelReservationGatewayResult Transient(string code) => new() { Code = code, Message = message, Retryable = true };
        if (resultCode == ReservationRules.CodeErrBusy)
            return Transient(ChannelReservationGatewayCodes.Busy);
        if (resultCode is ReservationEditRules.CodeErrState or ReservationRules.CodeErrDay or ReservationRules.CodeNoSystemDate
            || (resultCode is null && response.Field is null))
        {
            _logger.LogWarning("Cổng kênh bán: lệnh đặt phòng lỗi tạm ({ResultCode})", resultCode ?? "không mã");
            return Transient(ChannelReservationGatewayCodes.SystemError);
        }

        var mapped = resultCode switch
        {
            ReservationRules.CodeNoRooms => ChannelReservationGatewayCodes.NoRooms,
            ReservationRules.CodeErrLimit => ChannelReservationGatewayCodes.OverLimit,
            ReservationRules.CodeMissingPrice or ReservationRules.CodeMissingTier => ChannelReservationGatewayCodes.MissingPrice,
            "ONLINE_CODE_DUPLICATE" => ChannelReservationGatewayCodes.Exists,
            ChannelReservationGatewayCodes.BillBalance => ChannelReservationGatewayCodes.BillBalance,
            _ => ChannelReservationGatewayCodes.InvalidData,
        };
        return new ChannelReservationGatewayResult { Code = mapped, Message = message };
    }

    private static string ShortageMessage(IEnumerable<ReservationStockShortageDTO> shortages)
        => string.Join("; ", shortages.Select(x => ChannelOrderReasons.MsgNoRooms(x.RoomTypeName, x.ShortAt, Math.Max(1, x.Requested - x.Available))));

    private static ChannelReservationGatewayResult Result(string code, string? message, ChannelReservationGatewayReference? target = null)
        => new() { Code = code, Message = message, ReservationId = target?.ReservationId, BookingReference = target?.BookingReference };

    private static string PriceKey(IReadOnlyDictionary<DateTime, decimal> nights)
        => string.Join(';', nights.OrderBy(x => x.Key).Select(x => $"{x.Key:yyyyMMdd}={x.Value.ToString(CultureInfo.InvariantCulture)}"));

    private static string RequestId(string onlineCode, string version, string step)
        => "ch-" + ChannelOrderNormalizer.Hash(string.Join('\n', onlineCode, version, step))[..48];

    private static string Stamp(DateTime? value) => value?.Ticks.ToString(CultureInfo.InvariantCulture) ?? "0";

    private static string OrdererName(string? name)
    {
        var trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length == 0)
            return DefaultGuestName;
        return trimmed.Length <= 100 ? trimmed : trimmed[..100].TrimEnd();
    }

    // Kênh gửi chữ tự do: ô sai dạng thì bỏ, không để cả đơn hỏng vì nó ([AI-PROPOSED]; vẫn cần ít nhất một liên hệ hợp lệ — R-06-02-18).
    private static string? Phone(string? phone) => ReservationRules.CheckPhone(phone, out var cleaned) is null ? cleaned : null;

    private static string? Email(string? email) => ReservationRules.CheckEmail(email, out var cleaned) is null ? cleaned : null;
}

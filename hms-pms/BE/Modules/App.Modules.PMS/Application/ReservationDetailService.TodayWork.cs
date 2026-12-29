using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần «Việc hôm nay» của <see cref="ReservationDetailService"/> (F-06-01 R-06-01-30, 2026-12-28). CHỈ ĐỌC.</summary>
public partial class ReservationDetailService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-01-30: điều kiện lấy từ <see cref="ReservationDayWorkRules"/> (NA-02, NA-03, NA-04) và VW-06 <see cref="IFolioBalanceView.GetRoomsMissingNightAsync"/> (NA-06), <see cref="IFolioBalanceView.GetUnsettledFinalBillsAsync"/> (NA-07, NA-19), <see cref="IStayDeclarationDueView"/> (NA-05, NA-31) — không chép lại ở đây, để việc hiện ở đơn đúng là việc sẽ chặn Đóng ngày.
    /// [Side-effect] Chỉ đọc; số truy vấn không tăng theo số phòng; số dư Folio chỉ đọc khi có phòng đến hạn trả, giá đêm chỉ đọc khi có phòng thiếu tiền đêm.
    /// </remarks>
    public async Task<APIResponse<ReservationTodayWorkDTO>> GetTodayWork(int reservationId, CancellationToken ct = default)
    {
        try
        {
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ReservationTodayWorkDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            var result = new ReservationTodayWorkDTO { ReservationId = reservation.Id, SystemDate = (await _timeSystem.GetAsync(ct))?.Date };
            if (result.SystemDate is not { } date)
                return APIResponseWith<ReservationTodayWorkDTO>.StatusOk(result);

            var all = (await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct)).OrderBy(x => x.Id).ToList();
            var rooms = all.Where(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin).ToList();
            var work = await RoomWorkAsync(reservation.Id, rooms, date, ct);
            var unsettled = rooms.Count == all.Count ? [] : await UnsettledAsync(reservation.Id, date, ct);
            var reopen = RoomsToReopen(all, unsettled, date);
            var declaration = await DeclarationWorkAsync(reservation.Id, all, work, date, ct);
            var labels = await TodayRoomsAsync([.. work.Select(x => x.Room).Concat(reopen).Concat(declaration?.Rooms ?? []).Distinct()], ct);
            var folios = work.Exists(x => IsCheckout(x.Kind)) ? (await _folioBalance.GetOrderBalanceAsync(reservation.Id, null, ct))?.Folios ?? [] : [];   // MỘT lượt cho cả hai việc trả phòng
            var nightPrices = await NightPricesAsync(work.Where(x => x.Kind == EReservationTodayWork.RoomCharge).Select(x => x.Room.Id).ToList(), date, ct);
            foreach (var group in work.GroupBy(x => x.Kind))
                result.Items.Add(new ReservationTodayWorkItemDTO
                {
                    Kind = group.Key, Required = ReservationDayWorkRules.BlocksDayClose(group.Key), Since = SinceOf(group.Key, group.Select(x => x.Room)),
                    Amount = AmountOf(group.Key, group.Select(x => x.Room.Id).ToList(), folios, nightPrices), Rooms = group.Select(x => labels[x.Room.Id]).ToList(),
                });

            if (unsettled.Count > 0)
                result.Items.Add(new ReservationTodayWorkItemDTO
                {
                    Kind = EReservationTodayWork.Unsettled, Required = ReservationDayWorkRules.BlocksDayClose(EReservationTodayWork.Unsettled), Amount = unsettled.Sum(x => x.Balance),
                    SharedFolio = unsettled.Exists(x => x.FolioReservationRoomId is null),
                    Rooms = reopen.ConvertAll(x => labels[x.Id]),
                });

            if (declaration is { } undeclared)
            {
                undeclared.Item.Rooms = undeclared.Rooms.ConvertAll(x => labels[x.Id]);
                result.Items.Add(undeclared.Item);
            }

            var businessNow = ReservationActualTimeRules.BusinessNow(AppClock.Now, date);
            if (rooms.Exists(x => x.Status == EReservationRoomStatus.Booked) && new[] { reservation }.AsQueryable().Any(ReservationDayWorkRules.HoldExpired(businessNow)))
                result.Items.Add(new ReservationTodayWorkItemDTO { Kind = EReservationTodayWork.HoldExpired, Since = reservation.HoldUntil });

            result.Items = [.. result.Items.OrderBy(x => x.Kind)];
            result.IsRelevant = result.Items.Count > 0 || rooms.Exists(x => x.Status == EReservationRoomStatus.Checkin);
            return APIResponseWith<ReservationTodayWorkDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationTodayWorkDTO>(ex); }
    }

    /// <summary>
    /// Bill chưa về 0 của phòng đã trả / huỷ / No-show. Có bill khách còn nợ thì chỉ trả các bill NỢ (thu trước); hết nợ mới tới bill còn DƯ tiền của khách — cộng lẫn hai phía ra số không ai phải trả.
    /// </summary>
    private async Task<List<FolioBillBalance>> UnsettledAsync(int reservationId, DateTime date, CancellationToken ct)
    {
        var bills = await _folioBalance.GetUnsettledFinalBillsAsync(reservationId, date, ct);
        var owed = bills.Where(x => x.Balance > 0).ToList();
        return owed.Count > 0 ? owed : [.. bills];
    }

    /// <summary>
    /// Việc «chưa khai báo lưu trú»: mọi khách của phòng đang ở / đã trả còn phải khai (đã có hồ sơ hay chưa, còn hạn hay quá hạn). Hồ sơ còn sót của phòng đã hoàn tác nhận phòng / huỷ thì không nêu: khách không lưu trú (R-07-01-4).
    /// Hồ sơ «dòng thiếu khách» chỉ nêu khi phòng không có khách nào khác để nêu; phòng đang ở CHƯA NHẬP KHÁCH đã có việc riêng (<see cref="EReservationTodayWork.GuestStaying"/>, phải làm trước). Không còn gì ⇒ null.
    /// </summary>
    private async Task<(ReservationTodayWorkItemDTO Item, List<ReservationRoom> Rooms)?> DeclarationWorkAsync(int reservationId, List<ReservationRoom> all, List<(EReservationTodayWork Kind, ReservationRoom Room)> work, DateTime date, CancellationToken ct)
    {
        var stayed = all.FindAll(x => x.Status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout);
        if (stayed.Count == 0)
            return null;
        var due = await _declarations.GetByReservationAsync(reservationId, date, ct);
        var known = work.Where(x => x.Kind == EReservationTodayWork.GuestStaying).Select(x => x.Room.Id).Concat(due.Rows.Where(x => x.HasGuest).Select(x => x.ReservationRoomId)).ToHashSet();
        var rows = due.Rows.Where(x => stayed.Exists(r => r.Id == x.ReservationRoomId) && (x.HasGuest || !known.Contains(x.ReservationRoomId))).ToList();
        if (rows.Count == 0)
            return null;
        var since = rows.Min(x => x.Deadline);
        return (new ReservationTodayWorkItemDTO
        {
            Kind = EReservationTodayWork.Declaration, Required = ReservationDayWorkRules.BlocksDayClose(EReservationTodayWork.Declaration), Since = since, Late = since < due.Now,
            GuestCount = rows.Count(x => x.HasGuest), NeedsRefresh = rows.Exists(x => !x.HasRecord),
        }, stayed.FindAll(x => rows.Exists(r => r.ReservationRoomId == x.Id)));
    }

    /// <summary>
    /// Phòng nêu ở việc «còn nợ» (Folio của phòng đã trả / huỷ là sổ đã đóng, R-08-01-38, phải hoàn tác thì mới nhận tiền lại): phòng có bill chưa về 0, kể cả phòng đóng từ hôm trước (màn mở Folio thay cho Hoàn tác); chỉ sổ quỹ chung chưa về 0 thì là phòng DUY NHẤT đóng trong ngày
    /// — đóng từ hai phòng trở lên ⇒ trống, người dùng xem Folio để biết khoản đó của phòng nào.
    /// </summary>
    private static List<ReservationRoom> RoomsToReopen(List<ReservationRoom> all, List<FolioBillBalance> bills, DateTime date)
    {
        var own = all.FindAll(x => bills.Exists(b => b.FolioReservationRoomId == x.Id));
        if (own.Count > 0 || bills.Count == 0)
            return own;
        var closedToday = all.FindAll(x => x.StatusDateSystem == DateOnly.FromDateTime(date));
        return closedToday.Count == 1 ? closedToday : [];
    }

    /// <summary>Việc của từng phòng còn mở. Một phòng đang ở có thể có hai việc (chưa ghi tiền đêm VÀ chưa nhập khách); phòng chưa đến chỉ có bước kế tiếp. Chỉ đọc: khách đang ở, loại phòng, VW-06.</summary>
    private async Task<List<(EReservationTodayWork Kind, ReservationRoom Room)>> RoomWorkAsync(int reservationId, List<ReservationRoom> rooms, DateTime date, CancellationToken ct)
    {
        var due = rooms.AsQueryable().Where(ReservationDayWorkRules.DueCheckout(date)).ToList();
        var arriving = rooms.AsQueryable().Where(ReservationDayWorkRules.NotArrived(date)).ToList();
        var staying = rooms.Where(x => x.Status == EReservationRoomStatus.Checkin).ToList();
        if (arriving.Count == 0 && staying.Count == 0)
            return [];

        var noGuest = await RoomsWithoutGuestAsync([.. arriving, .. staying], ct);
        var missing = staying.Count == 0 ? [] : (await _folioBalance.GetRoomsMissingNightAsync(reservationId, date, ct)).ToHashSet();
        return
        [
            .. due.Select(x => (ReservationDayWorkRules.CheckoutWork(x, date), x)),
            .. arriving.Select(x => (ReservationDayWorkRules.ArrivalWork(x, date, noGuest.Contains(x.Id)), x)),
            .. staying.Where(x => missing.Contains(x.Id)).Select(x => (EReservationTodayWork.RoomCharge, x)),
            .. staying.Where(x => noGuest.Contains(x.Id)).Select(x => (EReservationTodayWork.GuestStaying, x)),
        ];
    }

    /// <summary>Phòng-đơn phải có khách mà chưa có ai đang ở (<c>CheckOutTime</c> trống). Loại phòng Không lưu trú (hội trường) không đòi khách.</summary>
    private async Task<HashSet<int>> RoomsWithoutGuestAsync(List<ReservationRoom> rooms, CancellationToken ct)
    {
        var ids = rooms.ConvertAll(x => x.Id);
        var withGuest = (await _guests.SearchAsync(predicate: x => ids.Contains(x.ReservationRoomId) && x.CheckOutTime == null, select: x => x.ReservationRoomId, cancellationToken: ct)).ToHashSet();
        var nonLodging = _roomTypeNames is null ? [] : await NonLodgingRooms.TypeIdsAsync(_roomTypeNames, ct);
        return rooms.Where(x => !withGuest.Contains(x.Id) && !nonLodging.Contains(x.RoomTypeId)).Select(x => x.Id).ToHashSet();
    }

    /// <summary>Số phòng + tên loại phòng của các phòng có việc (đọc theo lô).</summary>
    private async Task<Dictionary<int, ReservationTodayWorkRoomDTO>> TodayRoomsAsync(List<ReservationRoom> rooms, CancellationToken ct)
    {
        if (rooms.Count == 0)
            return [];
        var codes = await RoomCodesAsync(rooms, ct);
        var typeIds = rooms.Select(x => x.RoomTypeId).Distinct().ToList();
        var types = _roomTypeNames is null ? [] : (await _roomTypeNames.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        return rooms.ToDictionary(x => x.Id, x => new ReservationTodayWorkRoomDTO
        {
            ReservationRoomId = x.Id, RoomCode = x.RoomId is { } id ? codes.GetValueOrDefault(id) : null, RoomTypeName = types.GetValueOrDefault(x.RoomTypeId), Status = x.Status, StatusDateSystem = x.StatusDateSystem,
        });
    }

    /// <summary>Mốc của việc quá hạn: ngày trả / ngày nhận sớm nhất; việc khác không có mốc.</summary>
    private static DateTime? SinceOf(EReservationTodayWork kind, IEnumerable<ReservationRoom> rooms) => kind switch
    {
        EReservationTodayWork.Overdue => rooms.Min(x => x.CheckOutTime),
        EReservationTodayWork.NotArrived => rooms.Min(x => x.CheckInTime),
        _ => null,
    };

    /// <summary>Việc trả phòng (đúng hạn hoặc quá hạn) — tiền là số dư còn nợ.</summary>
    private static bool IsCheckout(EReservationTodayWork kind) => kind is EReservationTodayWork.Overdue or EReservationTodayWork.CheckOut;

    /// <summary>Giá chốt đêm <paramref name="date"/> của các phòng thiếu tiền đêm, đọc theo lô (mỗi phòng một dòng hiệu lực mỗi đêm — chỉ mục duy nhất của bảng giá).</summary>
    private async Task<Dictionary<int, decimal>> NightPricesAsync(List<int> roomIds, DateTime date, CancellationToken ct)
    {
        if (roomIds.Count == 0)
            return [];
        var next = date.Date.AddDays(1);
        return (await _prices.SearchAsync(predicate: x => roomIds.Contains(x.ReservationRoomId) && x.IsEffective && x.Date >= date.Date && x.Date < next,
            select: x => new { x.ReservationRoomId, x.Price }, cancellationToken: ct)).ToDictionary(x => x.ReservationRoomId, x => x.Price);
    }

    /// <summary>
    /// Tiền của việc: ghi tiền phòng = tổng giá chốt đêm nay (một phòng chưa có giá ⇒ trống, không hiện tổng thiếu); trả phòng = tổng số dư các Folio phòng CÒN NỢ, không nợ ⇒ trống. Việc khác không có tiền.
    /// </summary>
    private static decimal? AmountOf(EReservationTodayWork kind, List<int> roomIds, IReadOnlyCollection<FolioFolioBalance> folios, Dictionary<int, decimal> nightPrices)
    {
        if (kind == EReservationTodayWork.RoomCharge)
            return roomIds.TrueForAll(nightPrices.ContainsKey) ? roomIds.Sum(x => nightPrices[x]) : null;
        if (!IsCheckout(kind))
            return null;
        var owed = folios.Where(x => x.FolioReservationRoomId is { } id && roomIds.Contains(id) && x.Balance > 0).Sum(x => x.Balance);
        return owed > 0 ? owed : null;
    }
}

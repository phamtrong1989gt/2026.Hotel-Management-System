using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-06 Danh sách khách đến và đi của <see cref="OperationsReportService"/> (R-15-06-6…30): Khách đến theo ngày nhận; Khách đi = nhánh Checkout theo <c>StatusDateSystem</c> ∪ nhánh Checkin theo ngày trả;
/// khối tổng hợp KHÔNG theo ô Trạng thái; Buồng phòng (Khách đến, Ngày = D); Số dư Folio (VW-06) + Bill khác 0 (VW-22) cho Khách đi; Gom theo đơn. Chỉ đọc; không ReadMark.
/// </summary>
public partial class OperationsReportService
{
    private static readonly EReservationRoomStatus[] _arrivalStatuses = [EReservationRoomStatus.NoShow, EReservationRoomStatus.Booked, EReservationRoomStatus.Cancel, EReservationRoomStatus.Checkin, EReservationRoomStatus.Checkout];
    private static readonly EReservationRoomStatus[] _arrivalDefault = [EReservationRoomStatus.Booked, EReservationRoomStatus.Checkin, EReservationRoomStatus.Checkout, EReservationRoomStatus.NoShow];
    private static readonly EReservationRoomStatus[] _departureStatuses = [EReservationRoomStatus.Checkin, EReservationRoomStatus.Checkout];

    /// <inheritdoc />
    public Task<APIResponse<OperationsReportArrivalPageDTO>> GetArrivalDeparture(OperationsReportArrivalQuery query, CancellationToken ct = default)
        => RunAsync("GetArrivalDeparture", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<OperationsReportArrivalPageDTO>.StatusOk(await BuildArrivalAsync(query, null, query.PageIndex, query.PageSize, token));
        }, ct, query);

    /// <inheritdoc />
    /// <remarks>[Rule] Đơn không thuộc khách sạn ⇒ NOT_FOUND (R-15-06-3); phòng-đơn khớp bộ lọc của đơn, cột như chế độ thường (R-15-06-23). [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<OperationsReportArrivalRowDTO>>> GetArrivalDepartureRooms(OperationsReportArrivalRoomsQuery query, CancellationToken ct = default)
        => RunAsync("GetArrivalDepartureRooms", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var id = query.ReservationId;
            if (!await _reservations.AnyAsync(x => x.Id == id, token))
                throw new OperationsReportException(OperationsReportRules.CodeNotFound, OperationsReportRules.MsgNotFound, nameof(query.ReservationId));
            var page = await BuildArrivalAsync(query, id, 1, 0, token, forceRows: true);
            return APIResponse<List<OperationsReportArrivalRowDTO>>.CreatePaged(Slice(page.Rows, query.PageIndex, query.PageSize), page.Rows.Count, query.PageSize, query.PageIndex);
        }, ct, query);

    /// <summary>
    /// Hàm làm gì: dựng Khách đến / Khách đi cho Ngày (R-15-06-10, 11), áp Loại phòng + Tìm kiếm (hai nhánh — R-15-06-9), tính khối tổng hợp (R-15-06-22), áp Trạng thái, ghép cột, sắp, gom theo đơn, phân trang.
    /// Tác dụng phụ: đọc VW-01, VW-03, VW-04, VW-21, VW-09, VW-07 (+ VW-06 / VW-22 khi Khách đi).
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="reservationId">Chỉ phòng-đơn của đơn này (M5) hoặc null.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <param name="forceRows">Luôn trả dòng phòng-đơn (M5) dù bật Gom theo đơn.</param>
    /// <returns>Kết quả.</returns>
    private async Task<OperationsReportArrivalPageDTO> BuildArrivalAsync(OperationsReportArrivalQuery query, int? reservationId, int pageIndex, int pageSize, CancellationToken ct, bool forceRows = false)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        OperationsReportRules.ValidateOption(query.Tab, 1, nameof(query.Tab));
        var departures = query.Tab == 1;
        var statuses = ParseStatuses(query.Statuses, departures);
        var key = OperationsReportRules.NormalizeKeyword(query.Keyword);
        var day = (query.Date ?? systemDate).Date;
        var dataAt = Now();
        var typeIds = (query.RoomTypeIds ?? []).Distinct().ToList();
        var types = (await _roomTypes.GetAllAsync(ct)).ToDictionary(x => x.Id);
        if (typeIds.Any(x => !types.ContainsKey(x)))
            throw new OperationsReportException(OperationsReportRules.CodeNotFound, OperationsReportRules.MsgNotFound, nameof(query.RoomTypeIds));

        var candidates = await _reservationRooms.SearchAsync(predicate: StayPredicate(day, departures), orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct);
        var stays = candidates.Where(x => (typeIds.Count == 0 || typeIds.Contains(x.RoomTypeId)) && (reservationId is null || x.ReservationId == reservationId)).ToList();

        var reservations = (await ReservationsAsync(stays.Select(x => x.ReservationId), ct)).ToDictionary(x => x.Id);
        var rooms = await RoomsAsync(stays.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), ct);
        var guestLines = await GuestLinesAsync(stays.Select(x => x.Id), ct);
        var guestNames = await CustomerNamesAsync(guestLines.Values.SelectMany(x => x).Select(x => x.CustomerId), ct);
        var stayGuests = stays.ToDictionary(x => x.Id, x => (guestLines.GetValueOrDefault(x.Id) ?? [])
            .Where(g => OperationsReportMath.IsGuestAt(g.CheckInTime, g.CheckOutTime, x.CheckInTime, x.CheckOutTime, day)).ToList());

        if (key is not null)
        {
            var byReservation = await KeywordReservationsAsync(key, ct);
            stays = stays.Where(x => byReservation.Contains(x.ReservationId)
                || OperationsReportMath.Matches(key, x.RoomId is { } r && rooms.TryGetValue(r, out var room) ? room.Code : null)
                || stayGuests[x.Id].Any(g => OperationsReportMath.Matches(key, guestNames.GetValueOrDefault(g.CustomerId)))).ToList();
        }

        var summary = Summary(stays, departures);
        var matched = stays.Where(x => statuses.Contains(x.Status)).ToList();
        var partners = await PartnersAsync(reservations.Values.Select(x => x.PartnerId), ct);
        var showHousekeeping = !departures && day == systemDate;
        var waiting = showHousekeeping ? await OccupiedRoomIdsAsync(matched.Where(x => x.Status == EReservationRoomStatus.Booked && x.RoomId is not null).Select(x => x.RoomId!.Value), ct) : [];
        var (balances, nonZero) = departures ? await DepartureMoneyAsync(matched, ct) : (new Dictionary<int, decimal>(), new Dictionary<int, int>());

        var rows = matched.Select(x =>
        {
            var reservation = reservations.GetValueOrDefault(x.ReservationId);
            var guests = stayGuests[x.Id];
            var names = guests.Select(g => guestNames.GetValueOrDefault(g.CustomerId, string.Empty)).Where(n => n.Length > 0).Distinct().ToList();
            var room = x.RoomId is { } rid ? rooms.GetValueOrDefault(rid) : null;
            var expected = x.Adults + x.Childrens + x.Babies;
            decimal? balance = departures ? balances.GetValueOrDefault(x.Id) : null;
            int? bills = departures ? nonZero.GetValueOrDefault(x.Id) : null;
            return new OperationsReportArrivalRowDTO
            {
                ReservationRoomId = x.Id, ReservationId = x.ReservationId, BookingReference = reservation?.BookingReference ?? string.Empty, OrdererFullName = reservation?.OrdererFullName ?? string.Empty,
                PartnerName = reservation is null ? string.Empty : partners.GetValueOrDefault(reservation.PartnerId)?.Name ?? string.Empty,
                RoomCode = room?.Code ?? OperationsReportRules.LabelUnassigned, RoomTypeName = types.GetValueOrDefault(x.RoomTypeId)?.Name ?? string.Empty,
                CheckInTime = x.CheckInTime, CheckOutTime = x.CheckOutTime, Nights = x.RentalType == ERentalType.Day ? (x.CheckOutTime.Date - x.CheckInTime.Date).Days : null,
                RentalType = (byte)x.RentalType, Status = (byte)x.Status, StatusLabel = OperationsReportRules.StatusLabel(x.Status, departures),
                Guests = OperationsReportMath.GuestNames(names), GuestCount = guests.Select(g => g.CustomerId).Distinct().Count(),
                ExpectedGuests = !departures && x.Status == EReservationRoomStatus.Booked && guests.Count == 0 && expected > 0 ? expected : null,
                Housekeeping = showHousekeeping && x.Status == EReservationRoomStatus.Booked && room is not null
                    ? (waiting.Contains(room.Id) ? OperationsReportRules.LabelWaitPrevious : room.HousekeepingStatus.ToDisplayName()) : null,
                FolioBalance = balance, NonZeroBills = bills,
                Highlight = (!departures && x.Status == EReservationRoomStatus.Booked) || (departures && x.Status == EReservationRoomStatus.Checkin) || (balance ?? 0) != 0 || (bills ?? 0) > 0,
            };
        }).ToList();
        var departureTime = matched.ToDictionary(x => x.Id, x => x.Status == EReservationRoomStatus.Checkout ? x.ActualCheckOutTime ?? x.CheckOutTime : x.CheckOutTime);
        rows = (departures ? rows.OrderBy(x => departureTime[x.ReservationRoomId]) : rows.OrderBy(x => x.CheckInTime))
            .ThenBy(x => x.BookingReference, StringComparer.Ordinal).ThenBy(x => x.ReservationRoomId).ToList();

        var result = new OperationsReportArrivalPageDTO
        {
            Header = await HeaderAsync(EOperationsReportKind.ArrivalDeparture, ArrivalFilter(query, day, string.Join(",", statuses.Select(x => (int)x).Order()), string.Join(",", typeIds.Order()), key is not null), systemDate, dataAt, ct,
                ArrivalFilter(query, day, string.Join(", ", statuses.OrderBy(x => (int)x).Select(x => OperationsReportRules.StatusLabel(x, departures))),
                    typeIds.Count == 0 ? string.Empty : ReportFilterText.Names(typeIds, types.ToDictionary(x => x.Key, x => x.Value.Name)), key is not null)), Summary = summary,
            PageIndex = pageIndex, PageSize = pageSize, ShowHousekeeping = showHousekeeping,
        };
        if (query.GroupByReservation && !forceRows)
        {
            var groups = GroupArrivals(rows, matched, stayGuests, departures, departureTime);
            OperationsReportMath.EnsureEqual("ArrivalGroupCount", groups.Sum(x => x.RoomCount), rows.Count);
            result.Groups = Slice(groups, pageIndex, pageSize);
            result.TotalRows = groups.Count;
        }
        else
        {
            result.Rows = Slice(rows, pageIndex, pageSize);
            result.TotalRows = rows.Count;
        }

        return result;
    }

    /// <summary>Hàm làm gì: ô Trạng thái (R-15-06-8, 12): trống ⇒ mặc định của thẻ; giá trị ngoài miền của thẻ ⇒ PARAM_INVALID. Tác dụng phụ: không.</summary>
    /// <param name="values">Giá trị gửi lên.</param>
    /// <param name="departures">Thẻ Khách đi.</param>
    /// <returns>Tập trạng thái.</returns>
    private static HashSet<EReservationRoomStatus> ParseStatuses(List<int>? values, bool departures)
    {
        if (values is null || values.Count == 0)
            return [.. departures ? _departureStatuses : _arrivalDefault];
        var domain = departures ? _departureStatuses : _arrivalStatuses;
        var result = new HashSet<EReservationRoomStatus>();
        foreach (var value in values)
        {
            if (value is < 0 or > byte.MaxValue || !domain.Contains((EReservationRoomStatus)value))
                throw new OperationsReportException(OperationsReportRules.CodeParamInvalid, OperationsReportRules.MsgParamInvalid, "Statuses");
            result.Add((EReservationRoomStatus)value);
        }

        return result;
    }

    /// <summary>
    /// Hàm làm gì: điều kiện lấy phòng-đơn của MỘT ngày — Khách đến: ngày nhận trong ngày đó; Khách đi: Checkout có ngày hệ thống trả bằng ngày đó, hoặc Checkin có ngày trả bằng ngày đó
    /// (R-15-06-10, 11). MỘT nơi cho báo cáo Khách đến và đi và Dashboard (R-15-10-34). Tác dụng phụ: không.
    /// </summary>
    /// <param name="day">Ngày (chỉ phần ngày).</param>
    /// <param name="departures">Thẻ Khách đi.</param>
    /// <returns>Vị từ trên phòng-đơn (đã có phạm vi khách sạn của repository).</returns>
    internal static Expression<Func<ReservationRoom, bool>> StayPredicate(DateTime day, bool departures)
    {
        var next = day.AddDays(1);
        var dateOnly = DateOnly.FromDateTime(day);
        if (departures)
            return x => (x.Status == EReservationRoomStatus.Checkout && x.StatusDateSystem == dateOnly)
                || (x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime >= day && x.CheckOutTime < next);
        return x => x.CheckInTime >= day && x.CheckInTime < next;
    }

    /// <summary>Hàm làm gì: khối tổng hợp (R-15-06-22) — đếm phòng-đơn, KHÔNG theo ô Trạng thái. Tác dụng phụ: không.</summary>
    /// <param name="stays">Phòng-đơn sau Ngày / Loại phòng / Tìm kiếm.</param>
    /// <param name="departures">Thẻ Khách đi.</param>
    /// <returns>Khối tổng hợp.</returns>
    internal static OperationsReportArrivalSummaryDTO Summary(IReadOnlyCollection<OperationsReportStayRow> stays, bool departures)
    {
        int Count(EReservationRoomStatus status) => stays.Count(x => x.Status == status);
        return departures
            ? new OperationsReportArrivalSummaryDTO { Expected = Count(EReservationRoomStatus.Checkin) + Count(EReservationRoomStatus.Checkout), Done = Count(EReservationRoomStatus.Checkout), Pending = Count(EReservationRoomStatus.Checkin) }
            : new OperationsReportArrivalSummaryDTO
            {
                Expected = Count(EReservationRoomStatus.Booked) + Count(EReservationRoomStatus.Checkin) + Count(EReservationRoomStatus.Checkout) + Count(EReservationRoomStatus.NoShow),
                Done = Count(EReservationRoomStatus.Checkin) + Count(EReservationRoomStatus.Checkout), Pending = Count(EReservationRoomStatus.Booked), NoShow = Count(EReservationRoomStatus.NoShow),
            };
    }

    /// <summary>Hàm làm gì: gom theo đơn (R-15-06-23): số phòng-đơn khớp, số khách khác nhau, ngày sớm / muộn nhất, trạng thái tổng hợp, Σ số dư Folio; sắp theo ngày rồi mã đặt phòng. Tác dụng phụ: không.</summary>
    /// <param name="rows">Dòng phòng-đơn đã ghép cột.</param>
    /// <param name="stays">Phòng-đơn khớp.</param>
    /// <param name="stayGuests">Khách còn ở của từng phòng-đơn.</param>
    /// <param name="departures">Thẻ Khách đi.</param>
    /// <param name="departureTime">Thời điểm trả của từng phòng-đơn.</param>
    /// <returns>Dòng đơn.</returns>
    private static List<OperationsReportArrivalGroupRowDTO> GroupArrivals(List<OperationsReportArrivalRowDTO> rows, List<OperationsReportStayRow> stays,
        Dictionary<int, List<ReservationRoomCustomer>> stayGuests, bool departures, Dictionary<int, DateTime> departureTime)
    {
        var stayById = stays.ToDictionary(x => x.Id);
        return rows.GroupBy(x => x.ReservationId).Select(g =>
        {
            var first = g.First();
            var date = departures ? g.Max(x => departureTime[x.ReservationRoomId]) : g.Min(x => x.CheckInTime);
            return new OperationsReportArrivalGroupRowDTO
            {
                ReservationId = g.Key, BookingReference = first.BookingReference, OrdererFullName = first.OrdererFullName, PartnerName = first.PartnerName, RoomCount = g.Count(),
                GuestCount = g.SelectMany(x => stayGuests[x.ReservationRoomId]).Select(x => x.CustomerId).Distinct().Count(), Date = date,
                StatusSummary = string.Join("; ", g.GroupBy(x => x.StatusLabel).OrderBy(s => stayById[s.First().ReservationRoomId].Status).Select(s => $"{s.Key} {s.Count()}")),
                FolioBalance = departures ? g.Sum(x => x.FolioBalance ?? 0) : null,
            };
        }).OrderBy(x => x.Date).ThenBy(x => x.BookingReference, StringComparer.Ordinal).ToList();
    }

    /// <summary>Hàm làm gì: đơn theo mã (VW-04), theo lô. Tác dụng phụ: một lần đọc mỗi lô.</summary>
    /// <param name="ids">Mã đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đơn.</returns>
    private async Task<List<Reservation>> ReservationsAsync(IEnumerable<int> ids, CancellationToken ct)
    {
        var result = new List<Reservation>();
        foreach (var batch in Batches(ids))
            result.AddRange(await _reservations.GetAllAsync(x => batch.Contains(x.Id), ct));
        return result;
    }

    /// <summary>
    /// Hàm làm gì: nhánh 1 của ô Tìm kiếm (R-15-06-9): đơn của khách sạn khớp một phần mã đặt phòng / tên đơn / người đặt (không phân biệt hoa thường, dấu); &gt; 100 đơn ⇒ KEYWORD_TOO_BROAD.
    /// Tác dụng phụ: một lần đếm + một lần đọc (chiếu bốn cột); quá <see cref="ScanLimitKeywordReservations"/> đơn ⇒ KEYWORD_TOO_BROAD trước khi đọc.
    /// </summary>
    /// <param name="key">Từ khoá đã gấp.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã đơn khớp.</returns>
    private async Task<HashSet<int>> KeywordReservationsAsync(string key, CancellationToken ct)
    {
        // A-131 mục 2 / review #47 blocker 3: so khớp bỏ dấu chỉ làm được trong bộ nhớ ⇒ ĐẾM đơn ở CSDL trước; vượt trần ⇒ KEYWORD_TOO_BROAD (không quét cả bảng).
        if (await _reservations.CountAsync(x => x.Id > 0, ct) > ScanLimitKeywordReservations)
            throw new OperationsReportException(OperationsReportRules.CodeKeywordTooBroad, OperationsReportRules.MsgKeywordTooBroad, "Keyword");
        var all = await _reservations.SearchAsync(predicate: null, orderBy: q => q.OrderBy(x => x.Id),
            select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference, BookingName = x.BookingName, OrdererFullName = x.OrdererFullName }, cancellationToken: ct);
        var matched = new HashSet<int>();
        foreach (var x in all)
        {
            ct.ThrowIfCancellationRequested();
            if (OperationsReportMath.Matches(key, x.BookingReference, x.BookingName, x.OrdererFullName))
                matched.Add(x.Id);
        }

        if (matched.Count > OperationsReportRules.Batch)
            throw new OperationsReportException(OperationsReportRules.CodeKeywordTooBroad, OperationsReportRules.MsgKeywordTooBroad, "Keyword");
        return matched;
    }

    /// <summary>Hàm làm gì: dòng VW-21 của các phòng-đơn (lô ≤ 100). Tác dụng phụ: một lần đọc mỗi lô.</summary>
    /// <param name="stayIds">Mã phòng-đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn → dòng khách.</returns>
    private async Task<Dictionary<int, List<ReservationRoomCustomer>>> GuestLinesAsync(IEnumerable<int> stayIds, CancellationToken ct)
    {
        var lines = new List<ReservationRoomCustomer>();
        foreach (var batch in Batches(stayIds))
            lines.AddRange(await _roomCustomers.GetAllAsync(x => batch.Contains(x.ReservationRoomId), ct));
        return lines.OrderBy(x => x.Id).GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <summary>Hàm làm gì: phòng đang có phòng-đơn Checkin giữ (khách cũ chưa trả — R-15-06-19). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="roomIds">Phòng đã xếp của dòng Chưa đến.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tập phòng đang có khách cũ.</returns>
    private async Task<HashSet<int>> OccupiedRoomIdsAsync(IEnumerable<int> roomIds, CancellationToken ct)
    {
        var ids = roomIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var held = await _reservationRooms.SearchAsync(predicate: x => x.Status == EReservationRoomStatus.Checkin && x.RoomId != null && ids.Contains(x.RoomId.Value),
            orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct);
        return held.Select(x => x.RoomId!.Value).ToHashSet();
    }

    /// <summary>
    /// Hàm làm gì: tiền của thẻ Khách đi (R-15-06-20): Số dư Folio của phòng-đơn (VW-06 theo đơn) + số bill khác 0 của Folio (VW-22 NonZero theo lô ≤ 100 mã đơn; lô rỗng không gọi).
    /// Tác dụng phụ: một lời gọi VW-06 mỗi đơn + VW-22 theo lô.
    /// </summary>
    /// <param name="stays">Phòng-đơn khớp.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn → số dư; phòng-đơn → số bill khác 0.</returns>
    private async Task<(Dictionary<int, decimal> Balances, Dictionary<int, int> NonZero)> DepartureMoneyAsync(IReadOnlyCollection<OperationsReportStayRow> stays, CancellationToken ct)
    {
        var balances = new Dictionary<int, decimal>();
        var ids = stays.Select(x => x.Id).ToHashSet();
        foreach (var reservationId in stays.Select(x => x.ReservationId).Distinct())
        {
            var order = await _balances.GetOrderBalanceAsync(reservationId, null, ct)
                ?? throw new OperationsReportException(OperationsReportRules.CodeReportFailed, OperationsReportRules.MsgReportFailed, "VW-06");
            foreach (var folio in order.Folios.Where(x => x.FolioReservationRoomId is { } id && ids.Contains(id)))
                balances[folio.FolioReservationRoomId!.Value] = folio.Balance;
        }

        var bills = await BillsAsync(stays.Select(x => x.ReservationId), SignNonZero, ct);
        var nonZero = bills.Where(x => x.FolioReservationRoomId is { } id && ids.Contains(id)).GroupBy(x => x.FolioReservationRoomId!.Value).ToDictionary(g => g.Key, g => g.Count());
        return (balances, nonZero);
    }

    /// <summary>Hàm làm gì: chuỗi bộ lọc cho đầu báo cáo / nhật ký (chỉ mã — ô Tìm kiếm ghi «Tìm kiếm: có nhập», R-15-06-29). Tác dụng phụ: không.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="day">Ngày.</param>
    /// <param name="statuses">Trạng thái.</param>
    /// <param name="hasKeyword">Có nhập Tìm kiếm.</param>
    /// <returns>Chuỗi.</returns>
    private static string ArrivalFilter(OperationsReportArrivalQuery query, DateTime day, string statuses, string roomTypes, bool hasKeyword)
        => $"Ngày: {OperationsReportRules.Day(day)}; Thẻ: {(query.Tab == 1 ? "Khách đi" : "Khách đến")}; Trạng thái: {statuses}"
           + (roomTypes.Length > 0 ? $"; Loại phòng: {roomTypes}" : string.Empty)
           + (hasKeyword ? "; Tìm kiếm: có nhập" : string.Empty) + (query.GroupByReservation ? "; Gom theo đơn" : string.Empty);
}

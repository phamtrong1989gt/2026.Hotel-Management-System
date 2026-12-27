using System.Linq.Expressions;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC CHUNG của <see cref="RevenueReportService"/>: giao dịch (VW-05) với ReadMark + đọc lặp ngày D (R-15-02-21, 22), phòng-đơn (VW-03), trạng thái ngày + số chốt (VW-14), Phòng khả dụng (VW-14 / VW-02).
/// Mọi truy vấn qua repository CÓ PHẠM VI (lọc khách sạn ở CSDL) và CHIẾU CỘT (<c>SearchAsync&lt;TResult&gt;</c>) — không tải thực thể đầy đủ, không N+1 (A-124 mục 2).
/// </summary>
public partial class RevenueReportService
{
    /// <summary>Trần cứng số giao dịch đọc một lần (= <see cref="RevenueReportRules.MaxScanTransactions"/>; test hạ được qua InternalsVisibleTo).</summary>
    internal int ScanLimitTransactions { get; set; } = RevenueReportRules.MaxScanTransactions;

    /// <summary>Trần cứng số phòng-đơn đọc một lần (= <see cref="RevenueReportRules.MaxScanStays"/>).</summary>
    internal int ScanLimitStays { get; set; } = RevenueReportRules.MaxScanStays;

    /// <summary>Chiếu cột cho DÒNG chi tiết (M6, Xuất M7 — KHÔNG Ghi chú; R-15-04-30, R-15-08-24).</summary>
    private static readonly Expression<Func<Transaction, Transaction>> ListSelect = x => new Transaction
    {
        Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, ReservationId = x.ReservationId, RoomId = x.RoomId, FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page,
        ServiceId = x.ServiceId, ServiceName = x.ServiceName, Quantity = x.Quantity, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total,
        ShiftId = x.ShiftId, ReferentType = x.ReferentType, CreatedUser = x.CreatedUser,
    };

    /// <summary>Chiếu cột cho bảng giao dịch M7 trên màn (thêm Ghi chú — R-15-08-24).</summary>
    private static readonly Expression<Func<Transaction, Transaction>> ListWithNoteSelect = x => new Transaction
    {
        Id = x.Id, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, ReservationId = x.ReservationId, RoomId = x.RoomId, FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page,
        ServiceId = x.ServiceId, ServiceName = x.ServiceName, Quantity = x.Quantity, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total,
        ShiftId = x.ShiftId, ReferentType = x.ReferentType, CreatedUser = x.CreatedUser, Note = x.Note,
    };

    /// <summary>
    /// Hàm làm gì: kiểm ReadMark client gửi lại khi lật trang / mở chi tiết (0 &lt; mốc ≤ mốc hiện tại — mốc lạ ⇒ PARAM_INVALID; R-15-08-26). Trống ⇒ mốc hiện tại. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="readMark">Mốc client gửi.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mốc dùng để lọc.</returns>
    private async Task<int> ResolveReadMarkAsync(int? readMark, CancellationToken ct)
    {
        var current = await ReadMarkAsync(ct);
        if (readMark is null)
            return current;
        if (readMark <= 0 || readMark > current)
            throw new RevenueReportException(RevenueReportRules.CodeParamInvalid, RevenueReportRules.MsgParamInvalid, "ReadMark");
        return readMark.Value;
    }

    /// <summary>Chiếu cột giao dịch (chỉ cột báo cáo cần).</summary>
    private static readonly Expression<Func<Transaction, RevenueReportTxRow>> TxSelect = x => new RevenueReportTxRow
    {
        Id = x.Id, DateSystem = x.DateSystem, ReservationId = x.ReservationId, FolioReservationRoomId = x.FolioReservationRoomId, RoomId = x.RoomId, ServiceId = x.ServiceId,
        BindingCode = x.BindingCode, IsDiscountTrans = x.IsDiscountTrans, Nature = x.Nature, PaymentKind = x.PaymentKind, IsCash = x.IsCash, HasRealCash = x.HasRealCash, Page = x.Page,
        Quantity = x.Quantity, TaxRate = x.TaxRate, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total, UseReservationRoomId = x.UseReservationRoomId, ShiftId = x.ShiftId, CreatedUser = x.CreatedUser, ReferentType = x.ReferentType, PostMode = x.PostMode,
    };

    /// <summary>Chiếu cột phòng-đơn.</summary>
    private static readonly Expression<Func<ReservationRoom, RevenueReportStayRow>> StaySelect = x => new RevenueReportStayRow
    {
        Id = x.Id, ReservationId = x.ReservationId, RoomTypeId = x.RoomTypeId, RoomId = x.RoomId, Status = x.Status, RentalType = x.RentalType,
        CheckInTime = x.CheckInTime, CheckOutTime = x.CheckOutTime, StatusDateSystem = x.StatusDateSystem,
    };

    /// <summary>Hàm làm gì: ReadMark = <c>Id</c> lớn nhất của <c>Transaction</c> khách sạn lúc đọc (R-15-02-21); chưa có giao dịch ⇒ 0. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mốc đọc.</returns>
    private async Task<int> ReadMarkAsync(CancellationToken ct)
    {
        var top = await _transactions.SearchTopAsync(1, predicate: null, orderBy: q => q.OrderByDescending(x => x.Id), select: x => new Transaction { Id = x.Id }, cancellationToken: ct);
        return top.Count == 0 ? 0 : top[0].Id;
    }

    /// <summary>
    /// Hàm làm gì: giao dịch có <c>DateSystem</c> trong [<paramref name="from"/>, <paramref name="to"/>] (R-15-02-21): phần ngày &lt; D lọc <c>Id ≤ mốc</c> (mốc nhận ở lần đọc đầu hoặc <paramref name="readMark"/>),
    /// phần ngày D (khi khoảng chứa D) đọc LẶP tới khi ổn định. Tác dụng phụ: 2–6 lần đọc; ngày D không ổn định sau 5 lượt ⇒ REPORT_FAILED.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="readMark">Mốc có sẵn (lật trang) hoặc null.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>(dòng, mốc).</returns>
    private async Task<(List<RevenueReportTxRow> Rows, int ReadMark)> ReadTransactionsAsync(DateTime from, DateTime to, DateTime systemDate, int? readMark, CancellationToken ct)
    {
        var mark = readMark ?? await ReadMarkAsync(ct);
        var rows = new List<RevenueReportTxRow>();
        var pastEnd = to < systemDate ? to : systemDate.AddDays(-1);
        if (from <= pastEnd)
        {
            var start = from;
            var endExclusive = pastEnd.AddDays(1);
            if (await _transactions.CountAsync(x => x.DateSystem >= start && x.DateSystem < endExclusive && x.Id <= mark, ct) > ScanLimitTransactions)
                throw TooHeavy();
            rows.AddRange(await _transactions.SearchAsync(predicate: x => x.DateSystem >= start && x.DateSystem < endExclusive && x.Id <= mark,
                orderBy: q => q.OrderBy(x => x.Id), select: TxSelect, cancellationToken: ct));
        }

        if (from <= systemDate && systemDate <= to)
            rows.AddRange(await ReadStableDayAsync(systemDate, ct));
        var nonLodging = await NonLodgingRooms.StayIdsAsync(_roomTypes, _reservationRooms, rows.Where(RevenueReportMath.IsRoomCharge).Select(x => x.UseReservationRoomId), ct);
        foreach (var row in rows.Where(RevenueReportMath.IsRoomCharge))
            row.IsNonLodging = row.UseReservationRoomId is { } stay && nonLodging.Contains(stay);
        return (rows, mark);
    }

    /// <summary>
    /// Hàm làm gì: đọc LẶP phần ngày D (R-15-02-22; OQ-M15-056 mặc định 5): hai lượt liền nhau cùng chữ ký (<see cref="RevenueReportMath.Signature"/>) ⇒ nhận lượt sau; hết <see cref="RevenueReportRules.MaxStableReads"/> lượt ⇒ REPORT_FAILED.
    /// Tác dụng phụ: 2–5 lần đọc.
    /// </summary>
    /// <param name="day">Ngày D.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Giao dịch của ngày D.</returns>
    private async Task<List<RevenueReportTxRow>> ReadStableDayAsync(DateTime day, CancellationToken ct)
    {
        var start = day.Date;
        var next = start.AddDays(1);
        string? previous = null;
        if (await _transactions.CountAsync(x => x.DateSystem >= start && x.DateSystem < next, ct) > ScanLimitTransactions)
            throw TooHeavy();
        for (var round = 0; round < RevenueReportRules.MaxStableReads; round++)
        {
            ct.ThrowIfCancellationRequested();
            var rows = await _transactions.SearchAsync(predicate: x => x.DateSystem >= start && x.DateSystem < next, orderBy: q => q.OrderBy(x => x.Id), select: TxSelect, cancellationToken: ct);
            var signature = RevenueReportMath.Signature(rows);
            if (signature == previous)
                return rows;
            previous = signature;
        }

        throw new RevenueReportException(RevenueReportRules.CodeReportFailed, RevenueReportRules.MsgReportFailed, "StableReadDayD");
    }

    /// <summary>
    /// Hàm làm gì: phòng-đơn THUÊ NGÀY Booked / Checkin / Checkout giao khoảng đêm [<paramref name="from"/>, <paramref name="to"/>] (date(CheckIn) ≤ to, date(CheckOut) &gt; from — VW-03; R-15-01-18, 24).
    /// Tác dụng phụ: một lần đọc (chiếu cột).
    /// </summary>
    /// <param name="from">Đêm đầu.</param>
    /// <param name="to">Đêm cuối.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn.</returns>
    private async Task<List<RevenueReportStayRow>> ReadStaysAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var checkInBefore = to.Date.AddDays(1);
        var checkOutFrom = from.Date.AddDays(1);
        var excluded = await NonLodgingRooms.TypeIdsAsync(_roomTypes, ct);
        Expression<Func<ReservationRoom, bool>> predicate = x => x.RentalType == ERentalType.Day
            && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout)
            && x.CheckInTime < checkInBefore && x.CheckOutTime >= checkOutFrom && !excluded.Contains(x.RoomTypeId);
        if (await _reservationRooms.CountAsync(predicate, ct) > ScanLimitStays)
            throw TooHeavy();
        return await _reservationRooms.SearchAsync(predicate: predicate, orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct);
    }

    /// <summary>Hàm làm gì: lỗi «kỳ quá dài» khi số dòng phải đọc vượt trần cứng (A-131 mục 2) — dừng cả lần chạy, không trả nửa vời. Tác dụng phụ: không.</summary>
    /// <returns>Ngoại lệ nghiệp vụ.</returns>
    private static RevenueReportException TooHeavy()
        => new(RevenueReportRules.CodeRangeTooHeavy, RevenueReportRules.MsgRangeTooHeavy, "ToDate");

    /// <summary>Hàm làm gì: trạng thái các ngày trong [from, to] theo dòng Close / Reopen mới nhất (VW-14, bỏ SetDate — R-15-01-13). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngày ⇒ trạng thái.</returns>
    private async Task<Dictionary<DateTime, RevenueReportDayState>> DayStatesAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var start = from.Date;
        var endExclusive = to.Date.AddDays(1);
        var logs = await _nightLogs.GetAllAsync(x => x.Date >= start && x.Date < endExclusive && x.Action != ENightAuditAction.SetDate, ct);
        return RevenueReportMath.DayStates(logs);
    }

    /// <summary>
    /// Hàm làm gì: số chốt <c>AvailableRooms</c> theo dòng Close mới nhất của từng ngày (VW-14). <c>NightAuditAvailability</c> KHÔNG có HotelId ⇒ chỉ đọc theo mã dòng Close lấy từ repository CÓ PHẠM VI (R-15-08-3).
    /// Tác dụng phụ: tối đa một lần đọc.
    /// </summary>
    /// <param name="states">Trạng thái ngày (đã lọc khách sạn).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã dòng Close ⇒ (loại phòng ⇒ số chốt).</returns>
    private async Task<Dictionary<int, Dictionary<int, int>>> SnapshotsAsync(IReadOnlyDictionary<DateTime, RevenueReportDayState> states, CancellationToken ct)
    {
        var closeIds = states.Values.Where(x => x.Closed).Select(x => x.LatestId).Distinct().ToList();
        if (closeIds.Count == 0)
            return [];
        var rows = await _nightAvailability.GetAllAsync(x => closeIds.Contains(x.NightAuditLogId), ct);
        return rows.GroupBy(x => x.NightAuditLogId).ToDictionary(g => g.Key, g => g.GroupBy(x => x.RoomTypeId).ToDictionary(t => t.Key, t => t.Sum(x => x.AvailableRooms)));
    }

    /// <summary>
    /// Hàm làm gì: Phòng khả dụng theo (đêm, loại phòng) cho [from, to] (R-15-01-14…17): nhóm (a) số chốt; nhóm (b) <c>TotalRooms</c> của VW-02 đọc MỘT lần dạng bảng cho khoảng đêm nhóm (b) (R-15-01-15).
    /// Tác dụng phụ: 1–3 lần đọc.
    /// </summary>
    /// <param name="from">Đêm đầu.</param>
    /// <param name="to">Đêm cuối.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="roomTypeIds">Loại phòng tính.</param>
    /// <param name="states">Trạng thái ngày.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>(đêm, loại phòng) ⇒ Phòng khả dụng.</returns>
    private async Task<Dictionary<(DateTime Night, int RoomTypeId), int>> AvailabilityAsync(DateTime from, DateTime to, DateTime systemDate, IReadOnlyCollection<int> roomTypeIds,
        IReadOnlyDictionary<DateTime, RevenueReportDayState> states, CancellationToken ct)
    {
        var nights = RevenueReportMath.Days(from, to);
        var snapshots = await SnapshotsAsync(states, ct);
        var groupB = nights.Where(x => RevenueReportMath.SnapshotOf(x, systemDate, states, snapshots) is null).ToList();
        var totals = new Dictionary<(DateTime, int), int>();
        if (groupB.Count > 0)
        {
            var rows = await _availability.GetNightlyAsync(null, groupB.Min(), groupB.Max().AddDays(1), ct);
            foreach (var row in rows)
                totals[(row.Night.Date, row.RoomTypeId)] = row.TotalRooms;
        }

        return RevenueReportMath.Available(nights, roomTypeIds, systemDate, states, snapshots, totals, ct);
    }

    /// <summary>Hàm làm gì: khách sạn hiện đã gán ROOM_DAY chưa (VW-07; R-15-02-28). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>true khi đã gán.</returns>
    private Task<bool> RoomDayBoundAsync(CancellationToken ct) => _bindings.AnyAsync(x => x.BindingCode == RevenueReportRules.RoomDay, ct);

    /// <summary>
    /// Hàm làm gì: mọi mã loại phòng trong yêu cầu phải thuộc khách sạn đang chọn — đọc THEO ĐIỀU KIỆN (lọc, không 403) rồi so số; thiếu ⇒ «Không tìm thấy dữ liệu.» cho CẢ yêu cầu (R-15-01-6).
    /// Trả về: loại phòng của khách sạn (mọi loại khi rỗng), sắp Order rồi Code. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="ids">Mã trong yêu cầu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Loại phòng.</returns>
    private async Task<List<RoomType>> RoomTypesAsync(IReadOnlyCollection<int>? ids, CancellationToken ct)
    {
        var wanted = (ids ?? []).Distinct().ToList();
        var types = wanted.Count == 0 ? await _roomTypes.GetAllAsync(ct) : await _roomTypes.GetAllAsync(x => wanted.Contains(x.Id), ct);
        if (types.Count != wanted.Count && wanted.Count > 0)
            throw new RevenueReportException(RevenueReportRules.CodeNotFound, RevenueReportRules.MsgNotFound, "RoomTypeIds");
        return types.Where(x => !x.IsNonLodging).OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
    }
}

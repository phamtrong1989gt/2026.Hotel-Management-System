using System.Linq.Expressions;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC CHUNG của <see cref="OperationsReportService"/>: chiếu cột ở CSDL (VW-03 / VW-05 qua <c>SearchAsync&lt;TResult&gt;</c> — decisions #5), mốc đọc <c>ReadMark</c> + đọc lặp ngày D (R-15-07-21),
/// trạng thái đóng ngày + số chốt (VW-14), Phòng khả dụng (VW-14 / VW-02). Mọi repository đã lọc khách sạn (H1). Chỉ đọc.
/// </summary>
public partial class OperationsReportService
{
    /// <summary>Trần dòng giao dịch đọc về một lần (A-131 mục 2) — <c>internal</c> để test hạ trần mà không gieo 200.000 dòng.</summary>
    internal int ScanLimitTransactions { get; set; } = OperationsReportRules.MaxScanTransactions;

    /// <summary>Trần dòng biến động kho của kỳ đọc về một lần (A-131 mục 2) — <c>internal</c> để test hạ trần.</summary>
    internal int ScanLimitMovements { get; set; } = OperationsReportRules.MaxScanMovements;

    /// <summary>Trần số đơn quét cho ô Tìm kiếm Khách đến và đi (R-15-06-9) — <c>internal</c> để test hạ trần.</summary>
    internal int ScanLimitKeywordReservations { get; set; } = OperationsReportRules.MaxScanKeywordReservations;

    private static readonly Expression<Func<Transaction, OperationsReportTxRow>> TxSelect = x => new OperationsReportTxRow
    {
        Id = x.Id, DateSystem = x.DateSystem, ServiceId = x.ServiceId, BindingCode = x.BindingCode, IsDiscountTrans = x.IsDiscountTrans, Nature = x.Nature, Page = x.Page,
        ReferentType = x.ReferentType, PostMode = x.PostMode, TaxRate = x.TaxRate, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total,
        CreatedUser = x.CreatedUser, UseReservationRoomId = x.UseReservationRoomId,
    };

    private static readonly Expression<Func<ReservationRoom, OperationsReportStayRow>> StaySelect = x => new OperationsReportStayRow
    {
        Id = x.Id, ReservationId = x.ReservationId, RoomTypeId = x.RoomTypeId, RoomId = x.RoomId, Status = x.Status, RentalType = x.RentalType, CheckInTime = x.CheckInTime,
        CheckOutTime = x.CheckOutTime, ActualCheckOutTime = x.ActualCheckOutTime, StatusDateSystem = x.StatusDateSystem, Adults = x.Adults, Childrens = x.Childrens, Babies = x.Babies,
    };

    /// <summary>Hàm làm gì: <c>ReadMark</c> = Id lớn nhất của Transaction khách sạn lúc đọc đầu (R-15-07-21). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mốc (0 khi chưa có giao dịch).</returns>
    private async Task<int> ReadMarkAsync(CancellationToken ct)
    {
        var top = await _transactions.SearchTopAsync(1, predicate: null, orderBy: q => q.OrderByDescending(x => x.Id), select: x => new Transaction { Id = x.Id }, cancellationToken: ct);
        return top.Count == 0 ? 0 : top[0].Id;
    }

    /// <summary>
    /// Hàm làm gì: giao dịch DOANH THU (<c>Nature = 0</c>, lọc ở CSDL — review #47 major 5) có <c>DateSystem</c> trong [from, to] (VW-05, mọi Page — cặp huỷ tự triệt tiêu); ĐẾM ở CSDL trước, vượt trần ⇒ RANGE_TOO_HEAVY (A-131 mục 2): phần ngày &lt; D lọc <c>Id ≤ ReadMark</c>; phần ngày D đọc LẶP (R-15-07-21, R-15-10-19, R-15-12-29).
    /// Tác dụng phụ: một lần đọc mốc + một lần đọc phần đã qua + 1…5 lượt ngày D.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Giao dịch đã chiếu cột.</returns>
    private async Task<List<OperationsReportTxRow>> ReadTransactionsAsync(DateTime from, DateTime to, DateTime systemDate, CancellationToken ct)
    {
        var mark = await ReadMarkAsync(ct);
        var rows = new List<OperationsReportTxRow>();
        var pastEnd = to < systemDate ? to : systemDate.AddDays(-1);
        if (from <= pastEnd)
        {
            var start = from.Date;
            var endExclusive = pastEnd.Date.AddDays(1);
            if (await _transactions.CountAsync(x => x.DateSystem >= start && x.DateSystem < endExclusive && x.Id <= mark && x.Nature == OperationsReportRules.NatureRevenue, ct) > ScanLimitTransactions)
                throw TooHeavy();
            rows.AddRange(await _transactions.SearchAsync(predicate: x => x.DateSystem >= start && x.DateSystem < endExclusive && x.Id <= mark && x.Nature == OperationsReportRules.NatureRevenue,
                orderBy: q => q.OrderBy(x => x.Id), select: TxSelect, cancellationToken: ct));
        }

        if (from <= systemDate && systemDate <= to)
            rows.AddRange(await ReadStableDayAsync(systemDate, ct));
        var nonLodging = await NonLodgingRooms.StayIdsAsync(_roomTypes, _reservationRooms, rows.Where(OperationsReportMath.IsRoomCharge).Select(x => x.UseReservationRoomId), ct);
        foreach (var row in rows.Where(OperationsReportMath.IsRoomCharge))
            row.IsNonLodging = row.UseReservationRoomId is { } stay && nonLodging.Contains(stay);
        return rows;
    }

    /// <summary>Hàm làm gì: đọc ngày D lặp tới khi hai lượt liền nhau cùng chữ ký, tối đa 5 lượt; không ổn định ⇒ REPORT_FAILED (OQ-M15-056). Tác dụng phụ: 1…5 lần đọc.</summary>
    /// <param name="day">D.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Giao dịch của D.</returns>
    private async Task<List<OperationsReportTxRow>> ReadStableDayAsync(DateTime day, CancellationToken ct)
    {
        var start = day.Date;
        var next = start.AddDays(1);
        string? previous = null;
        if (await _transactions.CountAsync(x => x.DateSystem >= start && x.DateSystem < next && x.Nature == OperationsReportRules.NatureRevenue, ct) > ScanLimitTransactions)
            throw TooHeavy();
        for (var round = 0; round < OperationsReportRules.MaxStableReads; round++)
        {
            ct.ThrowIfCancellationRequested();
            var rows = await _transactions.SearchAsync(predicate: x => x.DateSystem >= start && x.DateSystem < next && x.Nature == OperationsReportRules.NatureRevenue, orderBy: q => q.OrderBy(x => x.Id), select: TxSelect, cancellationToken: ct);
            var signature = OperationsReportMath.Signature(rows);
            if (signature == previous)
                return rows;
            previous = signature;
        }

        throw new OperationsReportException(OperationsReportRules.CodeReportFailed, OperationsReportRules.MsgReportFailed, "StableReadDayD");
    }

    /// <summary>Hàm làm gì: lỗi «Kỳ quá dài…» (RANGE_TOO_HEAVY — A-131 mục 2, cùng câu #46). Tác dụng phụ: không.</summary>
    /// <returns>Ngoại lệ nghiệp vụ.</returns>
    private static OperationsReportException TooHeavy()
        => new(OperationsReportRules.CodeRangeTooHeavy, OperationsReportRules.MsgRangeTooHeavy, "ToDate");

    /// <summary>Hàm làm gì: phòng-đơn THUÊ NGÀY Checkin / Checkout phủ ít nhất một đêm của [from, to] (Phòng bán — R-15-07-10). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="from">Đêm đầu.</param>
    /// <param name="to">Đêm cuối.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Phòng-đơn đã chiếu cột.</returns>
    private async Task<List<OperationsReportStayRow>> ReadSoldStaysAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var checkInBefore = to.Date.AddDays(1);
        var checkOutFrom = from.Date.AddDays(1);
        var excluded = await NonLodgingRooms.TypeIdsAsync(_roomTypes, ct);
        return await _reservationRooms.SearchAsync(
            predicate: x => x.RentalType == ERentalType.Day && (x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout)
                && x.CheckInTime < checkInBefore && x.CheckOutTime >= checkOutFrom && !excluded.Contains(x.RoomTypeId),
            orderBy: q => q.OrderBy(x => x.Id), select: StaySelect, cancellationToken: ct);
    }

    /// <summary>Hàm làm gì: trạng thái đóng ngày của [from, to] (VW-14, bỏ SetDate). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngày → trạng thái.</returns>
    private async Task<Dictionary<DateTime, OperationsReportDayState>> DayStatesAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var start = from.Date;
        var endExclusive = to.Date.AddDays(1);
        var logs = await _nightLogs.GetAllAsync(x => x.Date >= start && x.Date < endExclusive && x.Action != ENightAuditAction.SetDate, ct);
        return OperationsReportMath.DayStates(logs);
    }

    /// <summary>
    /// Hàm làm gì: ngày đầu của kỳ Lũy kế tháng cho Công suất / ADR / RevPAR (R-15-10-48) = ngày muộn hơn giữa ngày 1 của tháng và ngày khách sạn bắt đầu hoạt động (ngày của dòng Close sớm nhất; chưa đóng ngày nào ⇒ D).
    /// Những đêm trước ngày đó khách sạn chưa bán phòng mà vẫn có phòng khả dụng theo cấu hình ⇒ không được vào mẫu số. Tác dụng phụ: một lần đọc một dòng.
    /// </summary>
    /// <param name="monthStart">Ngày 1 của tháng chứa X.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngày đầu của kỳ (có thể sau X khi X trước ngày bắt đầu hoạt động).</returns>
    private async Task<DateTime> MonthFromAsync(DateTime monthStart, DateTime systemDate, CancellationToken ct)
    {
        var first = await _nightLogs.SearchTopAsync(1, predicate: x => x.Action == ENightAuditAction.Close, orderBy: q => q.OrderBy(x => x.Date), select: x => new NightAuditLog { Date = x.Date }, cancellationToken: ct);
        var opening = first.Count == 0 ? systemDate.Date : first[0].Date.Date;
        return opening > monthStart ? opening : monthStart;
    }

    /// <summary>
    /// Hàm làm gì: số chốt khả dụng theo dòng Close (VW-14): Id dòng Close → (loại phòng → AvailableRooms); CHỈ đọc theo mã dòng Close đã lọc khách sạn (bảng không có HotelId). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="states">Trạng thái đóng ngày.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Id dòng Close → số chốt.</returns>
    private async Task<Dictionary<int, Dictionary<int, int>>> SnapshotsAsync(IReadOnlyDictionary<DateTime, OperationsReportDayState> states, CancellationToken ct)
    {
        var closeIds = states.Values.Where(x => x.Closed).Select(x => x.LatestId).Distinct().ToList();
        if (closeIds.Count == 0)
            return [];
        var rows = await _nightAvailability.GetAllAsync(x => closeIds.Contains(x.NightAuditLogId), ct);
        var excluded = await NonLodgingRooms.TypeIdsAsync(_roomTypes, ct);
        return rows.GroupBy(x => x.NightAuditLogId).ToDictionary(g => g.Key,
            g => g.GroupBy(x => x.RoomTypeId).ToDictionary(t => t.Key, t => excluded.Contains(t.Key) ? 0 : t.Sum(x => x.AvailableRooms)));
    }

    /// <summary>
    /// Hàm làm gì: Phòng khả dụng của từng đêm (R-15-07-9, R-15-10-7): ngày «Đã chốt» ⇒ Σ AvailableRooms của dòng Close; còn lại ⇒ Σ TotalRooms của VW-02 (MỘT lần gọi cho cả khoảng các đêm cần).
    /// Tác dụng phụ: tối đa một lần gọi VW-02.
    /// </summary>
    /// <param name="nights">Các đêm.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="states">Trạng thái đóng ngày.</param>
    /// <param name="snapshots">Số chốt.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đêm → Phòng khả dụng.</returns>
    private async Task<Dictionary<DateTime, int>> AvailableAsync(IReadOnlyList<DateTime> nights, DateTime systemDate, IReadOnlyDictionary<DateTime, OperationsReportDayState> states,
        IReadOnlyDictionary<int, Dictionary<int, int>> snapshots, CancellationToken ct)
    {
        var live = LiveNights(nights, systemDate, states, snapshots);
        var rows = live.Count == 0 ? [] : await LodgingNightsAsync(live.Min(), live.Max().AddDays(1), ct);
        return AvailableFrom(nights, systemDate, states, snapshots, rows);
    }

    /// <summary>Hàm làm gì: VW-02 của [from, to) BỎ loại phòng Không lưu trú (A-238) — mọi số công suất của báo cáo vận hành đi qua đây. Tác dụng phụ: một lần gọi VW-02 + một lần đọc loại phòng.</summary>
    /// <param name="from">Đêm đầu.</param>
    /// <param name="to">Đêm sau đêm cuối.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng (loại phòng, đêm).</returns>
    private async Task<List<ReservationNightAvailabilityDTO>> LodgingNightsAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var rows = await _availability.GetNightlyAsync(null, from, to, ct);
        var excluded = await NonLodgingRooms.TypeIdsAsync(_roomTypes, ct);
        return excluded.Count == 0 ? rows : rows.Where(x => !excluded.Contains(x.RoomTypeId)).ToList();
    }

    /// <summary>Hàm làm gì: các đêm KHÔNG có số chốt — Phòng khả dụng của chúng phải đọc từ VW-02. Tác dụng phụ: không.</summary>
    /// <param name="nights">Các đêm.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="states">Trạng thái đóng ngày.</param>
    /// <param name="snapshots">Số chốt.</param>
    /// <returns>Các đêm cần đọc sống.</returns>
    private static List<DateTime> LiveNights(IReadOnlyList<DateTime> nights, DateTime systemDate, IReadOnlyDictionary<DateTime, OperationsReportDayState> states,
        IReadOnlyDictionary<int, Dictionary<int, int>> snapshots)
        => nights.Where(x => SnapshotOf(x, systemDate, states, snapshots) is null).Select(x => x.Date).ToList();

    /// <summary>
    /// Hàm làm gì: ghép Phòng khả dụng của từng đêm từ số chốt và dòng VW-02 đã đọc sẵn (dòng của đêm ngoài <paramref name="nights"/> bỏ qua) — cho nơi gọi tự đọc VW-02 để dùng chung (R-15-10-18).
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="nights">Các đêm.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="states">Trạng thái đóng ngày.</param>
    /// <param name="snapshots">Số chốt.</param>
    /// <param name="rows">Dòng (loại phòng, đêm) của VW-02 phủ mọi đêm sống.</param>
    /// <returns>Đêm → Phòng khả dụng.</returns>
    private static Dictionary<DateTime, int> AvailableFrom(IReadOnlyList<DateTime> nights, DateTime systemDate, IReadOnlyDictionary<DateTime, OperationsReportDayState> states,
        IReadOnlyDictionary<int, Dictionary<int, int>> snapshots, IReadOnlyCollection<ReservationNightAvailabilityDTO> rows)
    {
        var totals = rows.GroupBy(x => x.Night.Date).ToDictionary(g => g.Key, g => g.Sum(x => x.TotalRooms));
        var result = new Dictionary<DateTime, int>();
        foreach (var night in nights)
        {
            var snapshot = SnapshotOf(night, systemDate, states, snapshots);
            result[night.Date] = snapshot is null ? totals.GetValueOrDefault(night.Date) : snapshot.Values.Sum();
        }

        return result;
    }

    /// <summary>Hàm làm gì: số chốt của đêm X khi X &lt; D, mới nhất là Close và dòng Close có số chốt; ngược lại null (nhóm VW-02). Tác dụng phụ: không.</summary>
    /// <param name="night">Đêm.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="states">Trạng thái đóng ngày.</param>
    /// <param name="snapshots">Số chốt.</param>
    /// <returns>Loại phòng → số chốt, hoặc null.</returns>
    private static Dictionary<int, int>? SnapshotOf(DateTime night, DateTime systemDate, IReadOnlyDictionary<DateTime, OperationsReportDayState> states, IReadOnlyDictionary<int, Dictionary<int, int>> snapshots)
        => night.Date < systemDate.Date && states.TryGetValue(night.Date, out var state) && state.Closed && snapshots.TryGetValue(state.LatestId, out var rows) && rows.Count > 0 ? rows : null;

    /// <summary>Hàm làm gì: khách sạn đã gán dịch vụ cho ROOM_DAY chưa (VW-07 — R-15-07-12). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>true khi đã gán.</returns>
    private Task<bool> RoomDayBoundAsync(CancellationToken ct) => _bindings.AnyAsync(x => x.BindingCode == OperationsReportRules.RoomDay, ct);

    /// <summary>Hàm làm gì: Id dòng Close CÓ số chốt (để gán nhãn «Đã chốt»). Tác dụng phụ: không.</summary>
    /// <param name="snapshots">Số chốt.</param>
    /// <returns>Tập Id.</returns>
    private static HashSet<int> SnapshotIds(IReadOnlyDictionary<int, Dictionary<int, int>> snapshots) => snapshots.Where(x => x.Value.Count > 0).Select(x => x.Key).ToHashSet();
}

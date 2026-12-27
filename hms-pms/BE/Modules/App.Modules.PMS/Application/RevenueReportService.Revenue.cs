using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-02 ADR (M3) và F-15-03 RevPAR (M4) của <see cref="RevenueReportService"/>: Doanh thu phòng theo mã gán đã chép (R-15-02-15…18), Phòng-đêm bán (VW-03), Phòng-đêm khả dụng (định nghĩa F-15-01),
/// theo ngày hoặc theo tháng (R-15-02-12). Công thức: <see cref="RevenueReportMath"/>.
/// </summary>
public partial class RevenueReportService
{
    /// <inheritdoc />
    public Task<APIResponse<RevenueReportPageDTO<RevenueReportAdrRowDTO>>> GetAdr(RevenueReportRangeQuery query, CancellationToken ct = default)
        => RunAsync("GetAdr " + PeriodFilter(query), async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<RevenueReportPageDTO<RevenueReportAdrRowDTO>>.StatusOk(await BuildAdrAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<RevenueReportPageDTO<RevenueReportRevparRowDTO>>> GetRevpar(RevenueReportRangeQuery query, CancellationToken ct = default)
        => RunAsync("GetRevpar " + PeriodFilter(query), async token =>
        {
            RevenueReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<RevenueReportPageDTO<RevenueReportRevparRowDTO>>.StatusOk(await BuildRevparAsync(query, query.PageIndex, query.PageSize, token));
        }, ct);

    /// <summary>
    /// Hàm làm gì: tính ADR (R-15-02-15…33): mỗi kỳ Tiền phòng / Phụ phí đến sớm / Phụ phí về muộn / Doanh thu phòng / Phòng-đêm bán / ADR / Doanh thu thuê giờ / Giảm giá; hàng Tổng từ tổng (ADR = tổng ÷ tổng);
    /// điều kiện gốc chưa cấu hình ROOM_DAY; phép kiểm cộng. Tham số: bộ lọc, trang (cỡ ≤ 0 ⇒ mọi dòng). Trả về: trang. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<RevenueReportPageDTO<RevenueReportAdrRowDTO>> BuildAdrAsync(RevenueReportRangeQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        RevenueReportRules.ValidateOption(query.ViewMode, 1, nameof(query.ViewMode));
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = RevenueReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        var dataAt = Now();
        var (txs, mark) = await ReadTransactionsAsync(from, to, systemDate, null, ct);
        var states = await DayStatesAsync(from, to, ct);
        var sold = RevenueReportMath.CountNights(await ReadStaysAsync(from, to, ct), from, to, RevenueReportMath.IsSold, ct);
        var notConfigured = RevenueReportMath.RoomDayNotConfigured(await RoomDayBoundAsync(ct), txs);
        var byDay = txs.ToLookup(x => x.DateSystem.Date);
        var monthly = query.ViewMode == 1;

        var rows = RevenueReportMath.Days(from, to).GroupBy(x => RevenueReportMath.PeriodKey(x, monthly))
            .Select(g => AdrRow(monthly ? RevenueReportRules.Month(g.Key) : RevenueReportRules.Day(g.Key), g.Key, g.SelectMany(day => byDay[day]).ToList(),
                sold.Where(x => g.Contains(x.Key.Night)).Sum(x => x.Value), g.Any(x => RevenueReportMath.IsProvisional(x, systemDate, states)),
                g.Any(x => RevenueReportMath.IsReopened(x, systemDate, states)), notConfigured))
            .ToList();
        var total = AdrRow(RevenueReportRules.LabelTotal, null, txs, sold.Values.Sum(), rows.Any(x => x.Provisional), rows.Any(x => x.Reopened), notConfigured);
        RevenueReportMath.EnsureSum("Adr.RoomDay", rows.Sum(x => x.RoomDay), total.RoomDay);
        RevenueReportMath.EnsureSum("Adr.EarlyIn", rows.Sum(x => x.EarlyIn), total.EarlyIn);
        RevenueReportMath.EnsureSum("Adr.LateOut", rows.Sum(x => x.LateOut), total.LateOut);
        RevenueReportMath.EnsureSum("Adr.SoldNights", rows.Sum(x => x.SoldNights), total.SoldNights);
        RevenueReportMath.EnsureSum("Adr.HourRevenue", rows.Sum(x => x.HourRevenue), total.HourRevenue);
        RevenueReportMath.EnsureSum("Adr.Discount", rows.Sum(x => x.Discount), total.Discount);
        if (total.RoomRevenue is { } roomRevenue)
            RevenueReportMath.EnsureSum("Adr.RoomRevenueParts", total.RoomDay + total.EarlyIn + total.LateOut, roomRevenue);

        return new RevenueReportPageDTO<RevenueReportAdrRowDTO>
        {
            Header = await HeaderAsync(ERevenueReportKind.Adr, PeriodFilter(query), systemDate, dataAt, mark, ct),
            Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize,
            HasSystemDay = to >= systemDate, HasReopenedDay = total.Reopened, RoomDayNotConfigured = notConfigured,
        };
    }

    /// <summary>Hàm làm gì: một dòng ADR từ giao dịch + phòng-đêm bán của kỳ (R-15-02-15, 25, 27, 28, 29). Tác dụng phụ: không.</summary>
    private static RevenueReportAdrRowDTO AdrRow(string label, DateTime? period, IReadOnlyCollection<RevenueReportTxRow> txs, int soldNights, bool provisional, bool reopened, bool notConfigured)
    {
        var roomDay = RevenueReportMath.SumByBinding(txs, RevenueReportRules.RoomDay);
        var earlyIn = RevenueReportMath.SumByBinding(txs, RevenueReportRules.EarlyIn);
        var lateOut = RevenueReportMath.SumByBinding(txs, RevenueReportRules.LateOut);
        var roomRevenue = roomDay + earlyIn + lateOut;
        return new RevenueReportAdrRowDTO
        {
            Label = label, Period = period, RoomDay = roomDay, EarlyIn = earlyIn, LateOut = lateOut, RoomRevenue = notConfigured ? null : roomRevenue, NonLodgingRevenue = RevenueReportMath.NonLodgingRevenue(txs), SoldNights = soldNights,
            Adr = notConfigured ? null : RevenueReportMath.Ratio(roomRevenue, soldNights), HourRevenue = RevenueReportMath.SumByBinding(txs, RevenueReportRules.RoomHour),
            Discount = RevenueReportMath.SumDiscount(txs), Provisional = provisional, Reopened = reopened,
        };
    }

    /// <summary>
    /// Hàm làm gì: tính RevPAR (R-15-03-14…33): Doanh thu phòng ÷ Phòng-đêm khả dụng TRỰC TIẾP; tham chiếu Phòng-đêm bán, Công suất, ADR; Giảm giá toàn đơn. Tham số: bộ lọc, trang. Trả về: trang. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<RevenueReportPageDTO<RevenueReportRevparRowDTO>> BuildRevparAsync(RevenueReportRangeQuery query, int pageIndex, int pageSize, CancellationToken ct)
    {
        RevenueReportRules.ValidateOption(query.ViewMode, 1, nameof(query.ViewMode));
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = RevenueReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        var dataAt = Now();
        var (txs, mark) = await ReadTransactionsAsync(from, to, systemDate, null, ct);
        var states = await DayStatesAsync(from, to, ct);
        var typeIds = (await RoomTypesAsync(null, ct)).Select(x => x.Id).ToList();
        var available = await AvailabilityAsync(from, to, systemDate, typeIds, states, ct);
        var sold = RevenueReportMath.CountNights(await ReadStaysAsync(from, to, ct), from, to, RevenueReportMath.IsSold, ct);
        var notConfigured = RevenueReportMath.RoomDayNotConfigured(await RoomDayBoundAsync(ct), txs);
        var byDay = txs.ToLookup(x => x.DateSystem.Date);
        var monthly = query.ViewMode == 1;

        var rows = RevenueReportMath.Days(from, to).GroupBy(x => RevenueReportMath.PeriodKey(x, monthly))
            .Select(g => RevparRow(monthly ? RevenueReportRules.Month(g.Key) : RevenueReportRules.Day(g.Key), g.Key, g.SelectMany(day => byDay[day]).ToList(),
                available.Where(x => g.Contains(x.Key.Night)).Sum(x => x.Value), sold.Where(x => g.Contains(x.Key.Night)).Sum(x => x.Value),
                g.Any(x => RevenueReportMath.IsProvisional(x, systemDate, states)), g.Any(x => RevenueReportMath.IsReopened(x, systemDate, states)), notConfigured))
            .ToList();
        var total = RevparRow(RevenueReportRules.LabelTotal, null, txs, available.Values.Sum(), sold.Values.Sum(), rows.Any(x => x.Provisional), rows.Any(x => x.Reopened), notConfigured);
        RevenueReportMath.EnsureSum("Revpar.RoomRevenue", rows.Sum(x => x.RoomRevenue ?? 0), total.RoomRevenue ?? 0);
        RevenueReportMath.EnsureSum("Revpar.AvailableNights", rows.Sum(x => x.AvailableNights), total.AvailableNights);
        RevenueReportMath.EnsureSum("Revpar.SoldNights", rows.Sum(x => x.SoldNights), total.SoldNights);
        RevenueReportMath.EnsureSum("Revpar.Discount", rows.Sum(x => x.Discount), total.Discount);

        return new RevenueReportPageDTO<RevenueReportRevparRowDTO>
        {
            Header = await HeaderAsync(ERevenueReportKind.Revpar, PeriodFilter(query), systemDate, dataAt, mark, ct),
            Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize,
            HasSystemDay = to >= systemDate, HasReopenedDay = total.Reopened, RoomDayNotConfigured = notConfigured,
        };
    }

    /// <summary>Hàm làm gì: một dòng RevPAR (R-15-03-23, 24, 26, 27, 28). Tác dụng phụ: không.</summary>
    private static RevenueReportRevparRowDTO RevparRow(string label, DateTime? period, IReadOnlyCollection<RevenueReportTxRow> txs, int availableNights, int soldNights, bool provisional, bool reopened, bool notConfigured)
    {
        var roomRevenue = txs.Where(RevenueReportMath.IsRoomRevenue).Sum(x => x.Total);
        return new RevenueReportRevparRowDTO
        {
            Label = label, Period = period, RoomRevenue = notConfigured ? null : roomRevenue, NonLodgingRevenue = RevenueReportMath.NonLodgingRevenue(txs), AvailableNights = availableNights, SoldNights = soldNights,
            Revpar = notConfigured ? null : RevenueReportMath.Ratio(roomRevenue, availableNights), OccupancyPercent = RevenueReportMath.Percent(soldNights, availableNights),
            Adr = notConfigured ? null : RevenueReportMath.Ratio(roomRevenue, soldNights), Discount = RevenueReportMath.SumDiscount(txs), Provisional = provisional, Reopened = reopened,
        };
    }

    /// <summary>Hàm làm gì: bộ lọc ADR / RevPAR dạng chuỗi. Tác dụng phụ: không.</summary>
    private static string PeriodFilter(RevenueReportRangeQuery query) => $"{RangeText(query.FromDate, query.ToDate)}; cách xem {(query.ViewMode == 1 ? "Theo tháng" : "Theo ngày")}";
}

using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-12 Báo cáo kiểm soát nội bộ của <see cref="OperationsReportService"/> (R-15-12-6…30): phần Đền bù và điều chỉnh (VW-05 có ReadMark, hai tập rời nhau, Giảm trừ, Tỷ lệ trên Doanh thu phòng) và phần
/// Điều chỉnh kiểm kê (VW-13 Adjustment nối dòng phiếu kiểm kê, nhóm Người lập / Người duyệt / Tuần thứ Hai). Hai phần phân trang RIÊNG. Chỉ đọc; màn chỉ có Xuất, bản in xem ở màn «Báo cáo» (R-15-12-34).
/// </summary>
public partial class OperationsReportService
{
    /// <inheritdoc />
    public Task<APIResponse<OperationsReportInternalControlDTO>> GetInternalControl(OperationsReportInternalControlQuery query, CancellationToken ct = default)
        => RunAsync("GetInternalControl", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            OperationsReportRules.ValidatePage(query.StockPageIndex, query.StockPageSize);
            return APIResponseWith<OperationsReportInternalControlDTO>.StatusOk(
                await BuildInternalControlAsync(query.FromDate, query.ToDate, query.ViewMode, query.PageIndex, query.PageSize, query.StockPageIndex, query.StockPageSize, token));
        }, ct, query);

    /// <summary>
    /// Hàm làm gì: dựng hai phần của báo cáo kiểm soát nội bộ cho kỳ [Từ, Đến] ≤ D, ≤ 366 ngày (R-15-12-6, 7). Tác dụng phụ: đọc VW-05 (ReadMark + đọc lặp D), VW-13 + phiếu kiểm kê, tên người dùng lõi.
    /// </summary>
    /// <param name="fromDate">Từ ngày.</param>
    /// <param name="toDate">Đến ngày.</param>
    /// <param name="viewMode">Xem theo.</param>
    /// <param name="pageIndex">Trang phần 1.</param>
    /// <param name="pageSize">Cỡ trang phần 1 (0 = mọi dòng).</param>
    /// <param name="stockPageIndex">Trang phần 2.</param>
    /// <param name="stockPageSize">Cỡ trang phần 2 (0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Báo cáo.</returns>
    private async Task<OperationsReportInternalControlDTO> BuildInternalControlAsync(DateTime? fromDate, DateTime? toDate, int viewMode, int pageIndex, int pageSize, int stockPageIndex, int stockPageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = OperationsReportRules.ValidateRange(fromDate, toDate, systemDate, OperationsReportRules.MsgToAfterSystem(systemDate));
        OperationsReportRules.ValidateOption(viewMode, 2, "ViewMode");
        var dataAt = Now();
        var revenue = await ReadTransactionsAsync(from, to, systemDate, ct);
        var (rows, total) = AdjustmentRows(revenue, viewMode);
        await _userMapping.MapUserObjectsAsync<OperationsReportInternalControlRowDTO, MinApplicationUserDTO>(rows);
        foreach (var row in rows)
            row.Label = ControlLabel(row, viewMode);

        var (stockRows, stockTotal) = await StockAdjustmentRowsAsync(from, to, ct);
        var period = $"Từ ngày: {OperationsReportRules.Day(from)}; Đến ngày: {OperationsReportRules.Day(to)}; Xem theo: ";
        var filter = $"{period}{viewMode}";
        var shown = period + viewMode switch { 1 => "Theo tháng", 2 => "Theo người và tháng", _ => "Theo người" };
        return new OperationsReportInternalControlDTO
        {
            Header = await HeaderAsync(EOperationsReportKind.InternalControl, filter, systemDate, dataAt, ct, shown),
            Rows = Slice(rows, pageIndex, pageSize), Total = total, TotalRows = rows.Count, PageIndex = pageIndex, PageSize = pageSize,
            StockRows = Slice(stockRows, stockPageIndex, stockPageSize), StockTotal = stockTotal, StockTotalRows = stockRows.Count, StockPageIndex = stockPageIndex, StockPageSize = stockPageSize,
            Notes = [OperationsReportRules.MsgInternalControlNote],
        };
    }

    /// <summary>
    /// Hàm làm gì: phần Đền bù và điều chỉnh (R-15-12-9…20) — THUẦN: đền bù / điều chỉnh theo <see cref="OperationsReportMath.IsCompensation"/> / <see cref="OperationsReportMath.IsAdjustment"/>; Tổng cộng và Trong đó thuần
    /// = số đối của Σ Total / Σ TotalFirstTax; Giảm trừ = Tổng cộng đền bù + điều chỉnh; mẫu số = Doanh thu phòng cả kỳ (Theo người) hoặc của tháng (Theo tháng, Theo người và tháng); Tỷ lệ một chữ số, mẫu 0 ⇒ null;
    /// sắp theo cách xem; hàng Tổng tính TỪ giao dịch rồi kiểm với Σ dòng (phép kiểm cộng). Tác dụng phụ: không.
    /// </summary>
    /// <param name="revenue">Giao dịch Revenue của kỳ.</param>
    /// <param name="viewMode">0 Theo người · 1 Theo tháng · 2 Theo người và tháng.</param>
    /// <returns>Dòng (chưa gắn tên) + hàng Tổng.</returns>
    internal static (List<OperationsReportInternalControlRowDTO> Rows, OperationsReportInternalControlRowDTO Total) AdjustmentRows(IReadOnlyCollection<OperationsReportTxRow> revenue, int viewMode)
    {
        static DateTime MonthOf(DateTime d) => new(d.Year, d.Month, 1);
        var monthRevenue = revenue.Where(OperationsReportMath.IsRoomRevenue).GroupBy(x => MonthOf(x.DateSystem)).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        var periodRevenue = monthRevenue.Values.Sum();
        var picked = revenue.Where(x => OperationsReportMath.IsCompensation(x) || OperationsReportMath.IsAdjustment(x)).ToList();
        var rows = picked.GroupBy(x => (User: viewMode == 1 ? (int?)null : x.CreatedUser, Month: viewMode == 0 ? (DateTime?)null : MonthOf(x.DateSystem)))
            .Select(g =>
            {
                var comp = g.Where(OperationsReportMath.IsCompensation).ToList();
                var adj = g.Where(x => !OperationsReportMath.IsCompensation(x)).ToList();
                var row = new OperationsReportInternalControlRowDTO
                {
                    UserId = g.Key.User, Month = g.Key.Month, CompensationCount = comp.Count, CompensationTotal = -comp.Sum(x => x.Total), CompensationNet = -comp.Sum(x => x.TotalFirstTax),
                    AdjustmentCount = adj.Count, AdjustmentTotal = -adj.Sum(x => x.Total), AdjustmentNet = -adj.Sum(x => x.TotalFirstTax),
                    RoomRevenue = g.Key.Month is { } m ? monthRevenue.GetValueOrDefault(m) : periodRevenue,
                };
                row.Deduction = row.CompensationTotal + row.AdjustmentTotal;
                row.Percent = OperationsReportMath.Percent(row.Deduction, row.RoomRevenue);
                return row;
            }).ToList();
        rows = viewMode switch
        {
            1 => rows.OrderBy(x => x.Month).ToList(),
            2 => rows.OrderBy(x => x.Month).ThenByDescending(x => x.Deduction).ThenBy(x => x.UserId).ToList(),
            _ => rows.OrderByDescending(x => x.Deduction).ThenBy(x => x.UserId).ToList(),
        };

        var compAll = picked.Where(OperationsReportMath.IsCompensation).ToList();
        var adjAll = picked.Where(x => !OperationsReportMath.IsCompensation(x)).ToList();
        var total = new OperationsReportInternalControlRowDTO
        {
            Label = OperationsReportRules.LabelTotal, CompensationCount = compAll.Count, CompensationTotal = -compAll.Sum(x => x.Total), CompensationNet = -compAll.Sum(x => x.TotalFirstTax),
            AdjustmentCount = adjAll.Count, AdjustmentTotal = -adjAll.Sum(x => x.Total), AdjustmentNet = -adjAll.Sum(x => x.TotalFirstTax), RoomRevenue = periodRevenue,
        };
        total.Deduction = total.CompensationTotal + total.AdjustmentTotal;
        total.Percent = OperationsReportMath.Percent(total.Deduction, periodRevenue);
        OperationsReportMath.EnsureEqual("ControlDeduction", rows.Sum(x => x.Deduction), total.Deduction);
        return (rows, total);
    }

    /// <summary>Hàm làm gì: nhãn dòng (tên người ghi lõi — không thấy thì mã; tháng MM/yyyy). Tác dụng phụ: không.</summary>
    /// <param name="row">Dòng đã gắn tên.</param>
    /// <param name="viewMode">Cách xem.</param>
    /// <returns>Nhãn.</returns>
    private static string ControlLabel(OperationsReportInternalControlRowDTO row, int viewMode)
    {
        var user = row.UserObject?.DisplayName is { Length: > 0 } name ? name : row.UserId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        var month = row.Month?.ToString("MM/yyyy", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        return viewMode switch { 1 => month, 2 => $"{user} · {month}", _ => user };
    }

    /// <summary>
    /// Hàm làm gì: phần Điều chỉnh kiểm kê (R-15-12-23…27): biến động Adjustment trong kỳ nối <c>StockCountLine.StockMovementId</c> ⇒ phiếu (Người lập = CreatedUser, Người duyệt = ResolvedUser; không nối được ⇒ «-»);
    /// nhóm (Người lập, Người duyệt, Tuần thứ Hai); giá trị = Σ |Quantity| × UnitPrice đã chép; sắp Tuần giảm dần rồi Giá trị giảm tồn giảm dần; hàng Tổng + phép kiểm. Tác dụng phụ: đọc sổ kho, dòng phiếu, phiếu, tên người dùng.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dòng + hàng Tổng.</returns>
    private async Task<(List<OperationsReportInternalStockRowDTO> Rows, OperationsReportInternalStockRowDTO Total)> StockAdjustmentRowsAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var end = to.AddDays(1);
        var movements = await _movements.SearchAsync(predicate: x => x.Type == EStockMovementType.Adjustment && x.Date >= from && x.Date < end, orderBy: q => q.OrderBy(x => x.Id),
            select: x => new StockMovement { Id = x.Id, Date = x.Date, Quantity = x.Quantity }, cancellationToken: ct);
        var lines = new List<StockCountLine>();
        foreach (var batch in Batches(movements.Select(x => x.Id)))
            lines.AddRange(await _stockCountLines.GetAllAsync(x => x.StockMovementId != null && batch.Contains(x.StockMovementId.Value), ct));
        var countIds = lines.Select(x => x.StockCountId).Distinct().ToList();
        var counts = countIds.Count == 0 ? [] : (await _stockCounts.GetAllAsync(x => countIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var lineOf = lines.GroupBy(x => x.StockMovementId!.Value).ToDictionary(g => g.Key, g => g.First());

        var facts = movements.Select(m =>
        {
            var line = lineOf.GetValueOrDefault(m.Id);
            var count = line is null ? null : counts.GetValueOrDefault(line.StockCountId);
            return (Creator: count?.CreatedUser ?? 0, Resolver: count?.ResolvedUser, Week: OperationsReportMath.WeekStart(m.Date), m.Quantity, Value: Math.Abs(m.Quantity) * (line?.UnitPrice ?? 0m));
        }).ToList();
        var rows = facts.GroupBy(x => (x.Creator, x.Resolver, x.Week))
            .Select(g => new OperationsReportInternalStockRowDTO
            {
                CreatedUser = g.Key.Creator, ResolvedUser = g.Key.Resolver, WeekStart = g.Key.Week,
                DecreaseCount = g.Count(x => x.Quantity < 0), DecreaseValue = g.Where(x => x.Quantity < 0).Sum(x => x.Value),
                IncreaseCount = g.Count(x => x.Quantity > 0), IncreaseValue = g.Where(x => x.Quantity > 0).Sum(x => x.Value),
            })
            .OrderByDescending(x => x.WeekStart).ThenByDescending(x => x.DecreaseValue).ThenBy(x => x.CreatedUser).ToList();
        await _userMapping.MapUserObjectsAsync<OperationsReportInternalStockRowDTO, MinApplicationUserDTO>(rows);
        var resolverIds = rows.Where(x => x.ResolvedUser is not null).Select(x => x.ResolvedUser!.Value).Distinct().ToList();
        var probes = resolverIds.Select(id => new OperationsReportInternalStockRowDTO { CreatedUser = id }).ToList();   // ánh xạ tên người duyệt qua khuôn CreatedUser của lõi (decisions #15)
        await _userMapping.MapUserObjectsAsync<OperationsReportInternalStockRowDTO, MinApplicationUserDTO>(probes);
        var resolverNames = probes.ToDictionary(x => x.CreatedUser, x => x.CreatedUserObject?.DisplayName);
        foreach (var row in rows)
        {
            row.Label = row.CreatedUser == 0 ? "-" : row.CreatedUserObject?.DisplayName ?? row.CreatedUser.ToString(System.Globalization.CultureInfo.InvariantCulture);
            row.ResolvedUserName = row.ResolvedUser is { } r ? resolverNames.GetValueOrDefault(r) ?? r.ToString(System.Globalization.CultureInfo.InvariantCulture) : "-";
        }

        var total = new OperationsReportInternalStockRowDTO
        {
            Label = OperationsReportRules.LabelTotal, ResolvedUserName = string.Empty, DecreaseCount = facts.Count(x => x.Quantity < 0), DecreaseValue = facts.Where(x => x.Quantity < 0).Sum(x => x.Value),
            IncreaseCount = facts.Count(x => x.Quantity > 0), IncreaseValue = facts.Where(x => x.Quantity > 0).Sum(x => x.Value),
        };
        OperationsReportMath.EnsureEqual("ControlStockValue", rows.Sum(x => x.DecreaseValue + x.IncreaseValue), total.DecreaseValue + total.IncreaseValue);
        return (rows, total);
    }
}

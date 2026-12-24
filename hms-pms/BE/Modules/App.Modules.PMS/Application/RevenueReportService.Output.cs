using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Xuất / In của <see cref="RevenueReportService"/> (LF-M15-02; R-15-01-37…42): chạy LẠI đúng bộ lọc của lần Xem (ReadMark mới), lấy mọi dòng, kiểm trần (Xuất 50.000 · In 2.000 — OQ-M15-021) TRƯỚC,
/// ghi MỘT dòng <c>adm.Log</c> của PMS TRƯỚC khi dựng tệp / trả bản in (không ghi được ⇒ LOG_FAILED, không tệp), rồi <c>IExportService.ExportRowsAsync</c> (cấu hình <c>Export/RevenueReport/&lt;Báo cáo&gt;/export.json</c>).
/// Vượt trần ⇒ không tệp, không nhật ký. Nhật ký chỉ có bộ lọc bằng ngày + MÃ và số dòng (R-15-01-40, R-15-13-28).
/// </summary>
public partial class RevenueReportService
{
    /// <inheritdoc />
    public Task<APIResponse<ExportFileDto>> Export(RevenueReportOutputCommand command, CancellationToken ct = default)
        => RunAsync($"Export {command.Report}", async token => command.Report switch
        {
            ERevenueReportKind.Occupancy => await ExportPageAsync(command, await BuildOccupancyAsync(ToOccupancy(command), 1, 0, token), command.ViewMode == 1 ? "OccupancyByType" : "Occupancy", token),
            ERevenueReportKind.Adr => await ExportPageAsync(command, await BuildAdrAsync(ToRange(command), 1, 0, token), "Adr", token),
            ERevenueReportKind.Revpar => await ExportPageAsync(command, await BuildRevparAsync(ToRange(command), 1, 0, token), "Revpar", token),
            ERevenueReportKind.ServiceRevenue => await ExportPageAsync(command, await BuildServiceRevenueAsync(ToService(command), 1, 0, token), "ServiceRevenue", token),
            ERevenueReportKind.RevenueBySource => await ExportPageAsync(command, await BuildRevenueBySourceAsync(ToSource(command), 1, 0, token), "RevenueBySource", token),
            ERevenueReportKind.NightAudit => await ExportNightAuditAsync(command, token),
            _ => throw new RevenueReportException(RevenueReportRules.CodeParamInvalid, RevenueReportRules.MsgParamInvalid, nameof(command.Report)),
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<RevenueReportPrintDTO>> Print(RevenueReportOutputCommand command, CancellationToken ct = default)
        => RunAsync($"Print {command.Report}", async token =>
        {
            var print = new RevenueReportPrintDTO();
            int count;
            switch (command.Report)
            {
                case ERevenueReportKind.Occupancy:
                    print.Occupancy = await BuildOccupancyAsync(ToOccupancy(command), 1, 0, token);
                    (print.Header, count) = (print.Occupancy.Header, print.Occupancy.TotalRows);
                    break;
                case ERevenueReportKind.Adr:
                    print.Adr = await BuildAdrAsync(ToRange(command), 1, 0, token);
                    (print.Header, count) = (print.Adr.Header, print.Adr.TotalRows);
                    break;
                case ERevenueReportKind.Revpar:
                    print.Revpar = await BuildRevparAsync(ToRange(command), 1, 0, token);
                    (print.Header, count) = (print.Revpar.Header, print.Revpar.TotalRows);
                    break;
                case ERevenueReportKind.ServiceRevenue:
                    print.ServiceRevenue = await BuildServiceRevenueAsync(ToService(command), 1, 0, token);
                    (print.Header, count) = (print.ServiceRevenue.Header, print.ServiceRevenue.TotalRows);
                    break;
                case ERevenueReportKind.RevenueBySource:
                    print.RevenueBySource = await BuildRevenueBySourceAsync(ToSource(command), 1, 0, token);
                    (print.Header, count) = (print.RevenueBySource.Header, print.RevenueBySource.TotalRows);   // Theo đối tác: đếm dòng ĐỐI TÁC như Xuất (R-15-13-29)
                    break;
                case ERevenueReportKind.NightAudit:
                    print.NightAudit = await BuildNightAuditAsync(command.Date, token);
                    // In KHÔNG gồm bảng giao dịch (R-15-08-31): trần tính trên các khối.
                    count = print.NightAudit.ServiceTypes.Count + print.NightAudit.Payments.Count + print.NightAudit.Shifts.Count + print.NightAudit.Checks.Count + print.NightAudit.Seal.Count;
                    print.Header = print.NightAudit.Header;
                    break;
                default:
                    throw new RevenueReportException(RevenueReportRules.CodeParamInvalid, RevenueReportRules.MsgParamInvalid, nameof(command.Report));
            }

            if (count > RevenueReportRules.PrintLimit)
                throw new RevenueReportException(RevenueReportRules.CodePrintLimit, RevenueReportRules.MsgLimit(RevenueReportRules.PrintLimit));
            await RequireOutputLogAsync("In", command.Report, print.Header.FilterCodes, count, token);
            return APIResponseWith<RevenueReportPrintDTO>.StatusOk(print);
        }, ct);

    /// <summary>
    /// Hàm làm gì: Xuất một báo cáo dạng bảng: kiểm trần trên số dòng, ghi nhật ký TRƯỚC, rồi dựng tệp gồm mọi dòng + hàng Tổng (bảng chính của cách xem — R-15-01-42). Tác dụng phụ: một dòng adm.Log + tệp trong bộ nhớ.
    /// </summary>
    /// <typeparam name="TRow">Kiểu dòng.</typeparam>
    /// <param name="command">Lệnh Xuất.</param>
    /// <param name="page">Báo cáo đủ dòng.</param>
    /// <param name="folder">Thư mục cấu hình cột <c>Export/RevenueReport/&lt;folder&gt;/export.json</c> (csproj chỉ chép tệp tên export.json).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    private async Task<APIResponse<ExportFileDto>> ExportPageAsync<TRow>(RevenueReportOutputCommand command, RevenueReportPageDTO<TRow> page, string folder, CancellationToken ct) where TRow : class
    {
        var count = page.TotalRows;
        if (count > RevenueReportRules.ExportLimit)
            throw new RevenueReportException(RevenueReportRules.CodeExportLimit, RevenueReportRules.MsgLimit(RevenueReportRules.ExportLimit));
        await RequireOutputLogAsync("Xuất", command.Report, page.Header.FilterCodes, count, ct);
        var rows = page.Rows.ToList();
        if (page.Total is not null)
            rows.Add(page.Total);
        return await _export.ExportRowsAsync(rows, $"{RevenueReportRules.LogObject}/{folder}", "export", ct);
    }

    /// <summary>
    /// Hàm làm gì: Xuất F-15-08 (R-15-08-30): trang tính «Giao dịch» — mọi giao dịch của ngày (≤ ReadMark mới), KHÔNG cột Ghi chú (R-15-08-24); trần 50.000 áp cho trang tính này. Tác dụng phụ: một dòng adm.Log + tệp.
    /// </summary>
    /// <param name="command">Lệnh Xuất.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    private async Task<APIResponse<ExportFileDto>> ExportNightAuditAsync(RevenueReportOutputCommand command, CancellationToken ct)
    {
        await RequireSystemDateAsync(ct);
        var (day, _) = await ResolveClosedDayAsync(command.Date, ct);
        var next = day.AddDays(1);
        var mark = await ReadMarkAsync(ct);
        var count = await _transactions.CountAsync(x => x.DateSystem >= day && x.DateSystem < next && x.Id <= mark, ct);
        if (count > RevenueReportRules.ExportLimit)
            throw new RevenueReportException(RevenueReportRules.CodeExportLimit, RevenueReportRules.MsgLimit(RevenueReportRules.ExportLimit));
        await RequireOutputLogAsync("Xuất", command.Report, NightAuditFilter(day), count, ct);
        var items = await _transactions.SearchAsync(predicate: x => x.DateSystem >= day && x.DateSystem < next && x.Id <= mark, orderBy: q => q.OrderBy(x => x.Id), select: ListSelect, cancellationToken: ct);
        var rows = await TransactionRowsAsync(items, includeNote: false, ct);
        return await _export.ExportRowsAsync(rows, $"{RevenueReportRules.LogObject}/NightAudit", "export", ct);
    }

    /// <summary>
    /// Hàm làm gì: ghi MỘT dòng nhật ký thao tác của lõi cho Xuất / In (R-15-01-39, 40): tên thao tác + mã truy vết M15-Fnn-EXPORT|PRINT + bộ lọc (ngày + MÃ) + số dòng; KHÔNG dữ liệu khách.
    /// Tác dụng phụ: một dòng adm.Log (lõi tự lưu); lỗi ⇒ ném LOG_FAILED (không tạo tệp, không mở bản in).
    /// </summary>
    /// <param name="operation">«Xuất» / «In».</param>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc.</param>
    /// <param name="count">Số dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    private Task RequireOutputLogAsync(string operation, ERevenueReportKind kind, string filter, int count, CancellationToken ct)
        => RequireOutputLogAsync(operation, $"{RevenueReportRules.TraceCode(kind)}-{(operation == "In" ? "PRINT" : "EXPORT")}", RevenueReportRules.ReportName(kind), filter, count, ct);

    /// <summary>Hàm làm gì: như trên với mã truy vết và tên báo cáo truyền thẳng (F-15-11). Tác dụng phụ: một dòng adm.Log; lỗi ⇒ ném LOG_FAILED.</summary>
    private async Task RequireOutputLogAsync(string operation, string trace, string reportName, string filter, int count, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            // Tên đối tượng = controller RevenueReport (= RevenueReportRules.LogObject); Id 0: báo cáo không có bản ghi riêng (module không sở hữu bảng — R-15-01-39).
            await _logService.AddLogAsync("RevenueReport", 0, $"{operation} {reportName} ({trace}): {filter}; {count} dòng");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không ghi được nhật ký thao tác {Trace}", trace);
            throw new RevenueReportException(RevenueReportRules.CodeLogFailed, RevenueReportRules.MsgLogFailed);
        }
    }

    private static RevenueReportOccupancyQuery ToOccupancy(RevenueReportOutputCommand c) => new() { FromDate = c.FromDate, ToDate = c.ToDate, ViewMode = c.ViewMode, RoomTypeIds = c.RoomTypeIds ?? [] };

    private static RevenueReportRangeQuery ToRange(RevenueReportOutputCommand c) => new() { FromDate = c.FromDate, ToDate = c.ToDate, ViewMode = c.ViewMode };

    private static RevenueReportServiceQuery ToService(RevenueReportOutputCommand c) => new()
    {
        FromDate = c.FromDate, ToDate = c.ToDate, ViewMode = c.ViewMode, ServiceTypeIds = c.ServiceTypeIds ?? [], DiscountFilter = c.DiscountFilter, GroupByDate = c.GroupByDate,
    };

    private static RevenueReportSourceQuery ToSource(RevenueReportOutputCommand c) => new()
    {
        FromDate = c.FromDate, ToDate = c.ToDate, ViewMode = c.ViewMode, PartnerGroupIds = c.PartnerGroupIds ?? [], IncludeUngrouped = c.IncludeUngrouped, PartnerIds = c.PartnerIds ?? [],
    };
}

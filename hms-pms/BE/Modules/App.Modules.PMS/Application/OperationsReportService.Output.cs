using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Xuất / In của <see cref="OperationsReportService"/> (LF-M15-02; R-15-05-44…47): chạy LẠI đúng bộ lọc của lần Xem, lấy mọi dòng, kiểm trần (Xuất 50.000 · In 2.000 — OQ-M15-021) TRƯỚC,
/// ghi MỘT dòng <c>adm.Log</c> của PMS TRƯỚC khi dựng tệp / trả bản in (không ghi được ⇒ LOG_FAILED, không tệp), rồi <c>IExportService.ExportRowsAsync</c> (cấu hình <c>Export/OperationsReport/&lt;Báo cáo&gt;/export.json</c>).
/// Vượt trần ⇒ không tệp, không nhật ký. Nhật ký chỉ có bộ lọc bằng ngày + MÃ, «Tìm kiếm: có nhập» và số dòng (R-15-05-47). Dashboard: không Xuất / In; Kiểm soát nội bộ: màn không có nút In, bản in xem ở màn «Báo cáo».
/// </summary>
public partial class OperationsReportService
{
    /// <inheritdoc />
    public Task<APIResponse<ExportFileDto>> Export(OperationsReportOutputCommand command, CancellationToken ct = default)
        => RunAsync($"Export {command.Report}", async token => command.Report switch
        {
            EOperationsReportKind.GuestLedger => await ExportPageAsync(command, await BuildGuestLedgerAsync(command.Keyword, command.BalanceKind, null, null, 1, 0, token), "GuestLedger", token),
            EOperationsReportKind.Deposit => await ExportPageAsync(command, await BuildDepositsAsync(command.Keyword, 1, 0, token), "Deposit", token),
            EOperationsReportKind.CityLedger => await ExportPageAsync(command, await BuildCityLedgerAsync(command.AsOfDate, command.PartnerId, 1, 0, token), "CityLedger", token),
            EOperationsReportKind.Stock => await ExportPageAsync(command, await BuildStockAsync(command.FromDate, command.ToDate, command.WarehouseIds, command.Keyword, command.OnlyWarning, 1, 0, token), "Stock", token),
            EOperationsReportKind.ArrivalDeparture => await ExportArrivalAsync(command, token),
            EOperationsReportKind.DailyFlash => await ExportFlashAsync(command, token),
            EOperationsReportKind.InternalControl => await ExportInternalControlAsync(command, token),
            _ => throw new OperationsReportException(OperationsReportRules.CodeParamInvalid, OperationsReportRules.MsgParamInvalid, nameof(command.Report)),
        }, ct, command);

    /// <inheritdoc />
    public Task<APIResponse<OperationsReportPrintDTO>> Print(OperationsReportOutputCommand command, CancellationToken ct = default)
        => RunAsync($"Print {command.Report}", async token =>
        {
            var print = new OperationsReportPrintDTO();
            int count;
            switch (command.Report)
            {
                case EOperationsReportKind.GuestLedger:
                    print.GuestLedger = await BuildGuestLedgerAsync(command.Keyword, command.BalanceKind, null, null, 1, 0, token);
                    (print.Header, count) = (print.GuestLedger.Header, print.GuestLedger.TotalRows);
                    break;
                case EOperationsReportKind.Deposit:
                    print.Deposits = await BuildDepositsAsync(command.Keyword, 1, 0, token);
                    (print.Header, count) = (print.Deposits.Header, print.Deposits.TotalRows);
                    break;
                case EOperationsReportKind.CityLedger:
                    print.CityLedger = await BuildCityLedgerAsync(command.AsOfDate, command.PartnerId, 1, 0, token);
                    (print.Header, count) = (print.CityLedger.Header, print.CityLedger.TotalRows);
                    break;
                case EOperationsReportKind.ArrivalDeparture:
                    print.ArrivalDeparture = await BuildArrivalAsync(ToArrival(command), null, 1, 0, token);
                    (print.Header, count) = (print.ArrivalDeparture.Header, print.ArrivalDeparture.TotalRows);
                    break;
                case EOperationsReportKind.DailyFlash:
                    print.DailyFlash = await BuildDailyFlashAsync(command.Date, token);
                    (print.Header, count) = (print.DailyFlash.Header, FlashLines(print.DailyFlash).Count);
                    break;
                case EOperationsReportKind.Stock:
                    print.Stock = await BuildStockAsync(command.FromDate, command.ToDate, command.WarehouseIds, command.Keyword, command.OnlyWarning, 1, 0, token);
                    (print.Header, count) = (print.Stock.Header, print.Stock.TotalRows);
                    break;
                case EOperationsReportKind.InternalControl:   // xem ở màn «Báo cáo» (R-15-12-39): trần tính trên cả hai phần như Xuất
                    print.InternalControl = await BuildInternalControlAsync(command.FromDate, command.ToDate, command.ViewMode, 1, 0, 1, 0, token);
                    (print.Header, count) = (print.InternalControl.Header, print.InternalControl.TotalRows + print.InternalControl.StockTotalRows);
                    break;
                default:   // Dashboard không có In (R-15-10-23)
                    throw new OperationsReportException(OperationsReportRules.CodeParamInvalid, OperationsReportRules.MsgParamInvalid, nameof(command.Report));
            }

            if (count > OperationsReportRules.PrintLimit)
                throw new OperationsReportException(OperationsReportRules.CodePrintLimit, OperationsReportRules.MsgLimit(OperationsReportRules.PrintLimit));
            await RequireOutputLogAsync("In", command.Report.GetValueOrDefault(), print.Header.FilterCodes, count, token);
            return APIResponseWith<OperationsReportPrintDTO>.StatusOk(print);
        }, ct, command);

    /// <summary>
    /// Hàm làm gì: Xuất một báo cáo dạng bảng: kiểm trần trên số dòng, ghi nhật ký TRƯỚC, rồi dựng tệp gồm mọi dòng + hàng Tổng (bảng chính — không hộp chi tiết, R-15-05-45). Tác dụng phụ: một dòng adm.Log + tệp.
    /// </summary>
    /// <typeparam name="TRow">Kiểu dòng.</typeparam>
    /// <param name="command">Lệnh Xuất.</param>
    /// <param name="page">Báo cáo đủ dòng.</param>
    /// <param name="folder">Thư mục cấu hình cột <c>Export/OperationsReport/&lt;folder&gt;/export.json</c>.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    private async Task<APIResponse<ExportFileDto>> ExportPageAsync<TRow>(OperationsReportOutputCommand command, OperationsReportPageDTO<TRow> page, string folder, CancellationToken ct) where TRow : class
    {
        var rows = page.Rows.ToList();
        await RequireExportLogAsync(command.Report.GetValueOrDefault(), page.Header.FilterCodes, rows.Count, ct);
        if (page.Total is not null)
            rows.Add(page.Total);
        return await _export.ExportRowsAsync(rows, $"{OperationsReportRules.LogObject}/{folder}", "export", ct);
    }

    /// <summary>Hàm làm gì: Xuất Khách đến và đi theo chế độ đang chọn (R-15-06-26): Gom theo đơn ⇒ mỗi đơn một dòng, tắt ⇒ mỗi phòng-đơn một dòng. Tác dụng phụ: một dòng adm.Log + tệp.</summary>
    /// <param name="command">Lệnh Xuất.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    private async Task<APIResponse<ExportFileDto>> ExportArrivalAsync(OperationsReportOutputCommand command, CancellationToken ct)
    {
        var page = await BuildArrivalAsync(ToArrival(command), null, 1, 0, ct);
        await RequireExportLogAsync(command.Report.GetValueOrDefault(), page.Header.FilterCodes, page.TotalRows, ct);
        return command.GroupByReservation
            ? await _export.ExportRowsAsync(page.Groups, $"{OperationsReportRules.LogObject}/ArrivalDepartureGroup", "export", ct)
            : await _export.ExportRowsAsync(page.Rows, $"{OperationsReportRules.LogObject}/ArrivalDeparture", "export", ct);
    }

    /// <summary>Hàm làm gì: Xuất Báo cáo nhanh cuối ngày (R-15-07-25): MỘT trang tính các dòng chỉ tiêu cùng thứ tự trang báo cáo (kể cả dải cảnh báo). Tác dụng phụ: một dòng adm.Log + tệp.</summary>
    /// <param name="command">Lệnh Xuất.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    private async Task<APIResponse<ExportFileDto>> ExportFlashAsync(OperationsReportOutputCommand command, CancellationToken ct)
    {
        var flash = await BuildDailyFlashAsync(command.Date, ct);
        var lines = FlashLines(flash);
        await RequireExportLogAsync(command.Report.GetValueOrDefault(), flash.Header.FilterCodes, lines.Count, ct);
        return await _export.ExportRowsAsync(lines, $"{OperationsReportRules.LogObject}/DailyFlash", "export", ct);
    }

    /// <summary>
    /// Hàm làm gì: Xuất Kiểm soát nội bộ (R-15-12-34…37): trang tính «Đền bù và điều chỉnh» (+ hàng Tổng); trần tính trên cả hai phần. Phần «Điều chỉnh kiểm kê» chưa có trang tính thứ hai (khuôn Xuất lõi một trang tính — GAP decisions #16).
    /// Tác dụng phụ: một dòng adm.Log + tệp.
    /// </summary>
    /// <param name="command">Lệnh Xuất.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    private async Task<APIResponse<ExportFileDto>> ExportInternalControlAsync(OperationsReportOutputCommand command, CancellationToken ct)
    {
        var report = await BuildInternalControlAsync(command.FromDate, command.ToDate, command.ViewMode, 1, 0, 1, 0, ct);
        await RequireExportLogAsync(command.Report.GetValueOrDefault(), report.Header.FilterCodes, report.TotalRows + report.StockTotalRows, ct);
        var rows = report.Rows.ToList();
        rows.Add(report.Total);
        return await _export.ExportRowsAsync(rows, $"{OperationsReportRules.LogObject}/InternalControl", "export", ct);
    }

    /// <summary>Hàm làm gì: kiểm trần Xuất (50.000) rồi ghi nhật ký (R-15-05-44, 46). Tác dụng phụ: một dòng adm.Log hoặc ném EXPORT_LIMIT (không nhật ký).</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc.</param>
    /// <param name="count">Số dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    private async Task RequireExportLogAsync(EOperationsReportKind kind, string filter, int count, CancellationToken ct)
    {
        if (count > OperationsReportRules.ExportLimit)
            throw new OperationsReportException(OperationsReportRules.CodeExportLimit, OperationsReportRules.MsgLimit(OperationsReportRules.ExportLimit));
        await RequireOutputLogAsync("Xuất", kind, filter, count, ct);
    }

    /// <summary>
    /// Hàm làm gì: ghi MỘT dòng nhật ký thao tác của lõi cho Xuất / In (R-15-05-46, 47): tên thao tác + mã truy vết M15-Fnn-EXPORT|PRINT + bộ lọc (ngày + MÃ, «Tìm kiếm: có nhập») + số dòng; KHÔNG dữ liệu khách.
    /// Tác dụng phụ: một dòng adm.Log (lõi tự lưu); lỗi ⇒ ném LOG_FAILED (không tạo tệp, không mở bản in).
    /// </summary>
    /// <param name="operation">«Xuất» / «In».</param>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc.</param>
    /// <param name="count">Số dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    private async Task RequireOutputLogAsync(string operation, EOperationsReportKind kind, string filter, int count, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var trace = $"{OperationsReportRules.TraceCode(kind)}-{(operation == "In" ? "PRINT" : "EXPORT")}";
        try
        {
            // Tên đối tượng = controller OperationsReport (= OperationsReportRules.LogObject); Id 0: báo cáo không có bản ghi riêng (module không sở hữu bảng).
            await _logService.AddLogAsync("OperationsReport", 0, $"{operation} {OperationsReportRules.ReportName(kind)} ({trace}): {filter}; {count} dòng");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không ghi được nhật ký thao tác {Trace}", trace);
            throw new OperationsReportException(OperationsReportRules.CodeLogFailed, OperationsReportRules.MsgLogFailed);
        }
    }

    /// <summary>Hàm làm gì: dòng chỉ tiêu của Báo cáo nhanh cho tệp Xuất (R-15-07-25, 26) — cùng thứ tự trang báo cáo; «-» cho số suy ra mẫu 0 / chưa cấu hình. Tác dụng phụ: không.</summary>
    /// <param name="flash">Báo cáo.</param>
    /// <returns>Dòng.</returns>
    internal static List<OperationsReportFlashLineDTO> FlashLines(OperationsReportDailyFlashDTO flash)
    {
        static string Money(decimal? v) => v is { } x ? x.ToString("#,0", FolioRules.VietnameseNumbers) : "-";
        static string Pct(decimal? v) => v is { } x ? x.ToString("0.0", FolioRules.VietnameseNumbers) + "%" : "-";
        var state = flash.DataState switch { EOperationsDataState.Closed => "Đã chốt", EOperationsDataState.Provisional => "Tạm tính", _ => "Chưa có số chốt" };
        var lines = new List<OperationsReportFlashLineDTO>
        {
            new() { Block = "Ngày", Label = "Ngày kinh doanh", Value = OperationsReportRules.Day(flash.Date) },
            new() { Block = "Ngày", Label = "Trạng thái số liệu", Value = state + (flash.StateNote is null ? string.Empty : " — " + flash.StateNote) },
        };
        lines.AddRange(flash.Warnings.Select(w => new OperationsReportFlashLineDTO { Block = "Cảnh báo", Label = "Cảnh báo", Value = w }));
        lines.AddRange(
        [
            new() { Block = "Công suất", Label = "Phòng khả dụng", Value = flash.Available.ToString(CultureInfo.InvariantCulture) },
            new() { Block = "Công suất", Label = "Phòng bán", Value = flash.Sold.ToString(CultureInfo.InvariantCulture) },
            new() { Block = "Công suất", Label = "Công suất", Value = Pct(flash.OccupancyPercent) },
            new() { Block = "ADR và RevPAR", Label = "Doanh thu phòng", Value = Money(flash.RoomRevenue) },
            new() { Block = "ADR và RevPAR", Label = "ADR", Value = Money(flash.Adr) },
            new() { Block = "ADR và RevPAR", Label = "RevPAR", Value = Money(flash.Revpar) },
            new() { Block = "Doanh thu", Label = "Tiền DV", Value = Money(flash.TotalRevenue) },   // D12 (review UX 2026-12-24): MỘT dòng tiền dịch vụ như trên màn — bỏ «Trong đó: Tiền phòng / Thuê giờ / Dịch vụ khác»
            new() { Block = "Doanh thu", Label = "Trong đó phụ: Doanh thu thuần", Value = Money(flash.NetAmount) },
            new() { Block = "Doanh thu", Label = "Trong đó phụ: Phí dịch vụ", Value = Money(flash.ServiceCharge) },
            new() { Block = "Doanh thu", Label = "Trong đó phụ: Thuế", Value = Money(flash.Tax) },
            new() { Block = "Khách đến và đi", Label = "Phòng đến", Value = flash.Arrivals.ToString(CultureInfo.InvariantCulture) },
            new() { Block = "Khách đến và đi", Label = "Phòng đi", Value = flash.Departures.ToString(CultureInfo.InvariantCulture) },
            new() { Block = "Khách đến và đi", Label = "Khách đến", Value = flash.ArrivalGuests.ToString(CultureInfo.InvariantCulture) },
            new() { Block = "Khách đến và đi", Label = "Khách đi", Value = flash.DepartureGuests.ToString(CultureInfo.InvariantCulture) },
        ]);
        if (flash.NonLodgingRevenue != 0)   // chỉ khách sạn có loại Không lưu trú (A-238): dòng riêng ngay sau «Doanh thu phòng»
            lines.Insert(lines.FindIndex(x => x.Label == "Doanh thu phòng") + 1,
                new() { Block = "ADR và RevPAR", Label = "Doanh thu không lưu trú", Value = Money(flash.NonLodgingRevenue) });
        lines.AddRange(flash.TopServices.Select((s, i) => new OperationsReportFlashLineDTO { Block = "Top 5 dịch vụ", Label = $"{i + 1}. {s.Name}", Value = Money(s.Total) }));
        return lines;
    }

    private static OperationsReportArrivalQuery ToArrival(OperationsReportOutputCommand c) => new()
    {
        Date = c.Date, Tab = c.Tab, Statuses = c.Statuses, RoomTypeIds = c.RoomTypeIds, Keyword = c.Keyword, GroupByReservation = c.GroupByReservation,
    };
}

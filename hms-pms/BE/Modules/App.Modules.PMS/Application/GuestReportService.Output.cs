using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Xuất / In của <see cref="GuestReportService"/> (LF-M15-02; R-15-14-32…36 và tương ứng ở F-15-15…19): chạy LẠI đúng bộ lọc của lần Xem (mốc mới), lấy mọi dòng, kiểm trần (Xuất 50.000 · In 2.000 — OQ-M15-021)
/// TRƯỚC, ghi MỘT dòng <c>adm.Log</c> TRƯỚC khi dựng tệp / trả bản in (không ghi được ⇒ LOG_FAILED, không tệp), rồi <c>IExportService.ExportRowsAsync</c> (<c>Export/GuestReport/&lt;Báo cáo&gt;/export.json</c>).
/// Vượt trần ⇒ không tệp, không nhật ký. Nhật ký chỉ có bộ lọc bằng ngày + MÃ + cờ và số dòng; KHÔNG Ghi chú, KHÔNG dữ liệu cá nhân (DEV CHỐT 4).
/// </summary>
public partial class GuestReportService
{
    /// <summary>Trần dòng Xuất (= <see cref="GuestReportRules.ExportLimit"/>; test hạ được qua InternalsVisibleTo).</summary>
    internal int ExportRowLimit { get; set; } = GuestReportRules.ExportLimit;

    /// <summary>Trần dòng In (= <see cref="GuestReportRules.PrintLimit"/>; test hạ được qua InternalsVisibleTo).</summary>
    internal int PrintRowLimit { get; set; } = GuestReportRules.PrintLimit;

    /// <inheritdoc />
    public Task<APIResponse<ExportFileDto>> Export(GuestReportOutputCommand command, CancellationToken ct = default)
        => RunAsync($"Export {command.Report}", async token =>
        {
            var kind = command.Report ?? throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, nameof(command.Report));
            GuestReportException Over() => new(GuestReportRules.CodeExportLimit, GuestReportRules.MsgLimit(ExportRowLimit));
            switch (kind)
            {
                case EGuestReportKind.GuestsByNationality:
                {
                    var page = await BuildGuestsAsync(ToRange(command), 1, 0, token);
                    var rows = WithTotal(page.Rows, page.Total);
                    rows.AddRange(SummaryLines(page.Summary));
                    rows.AddRange(page.Header.Notes.Select(x => new GuestReportGuestRowDTO { Label = x }));   // chú thích Tạm tính (review #48 minor 11)
                    return await ExportRowsAsync(kind, page.Header.FilterCodes, page.TotalRows, rows, command.ViewMode == 1 ? "GuestsByClass" : "GuestsByNationality", token);
                }

                case EGuestReportKind.CancelNoShow:
                {
                    var page = await BuildCancelAsync(ToCancel(command), 1, 0, token);
                    var rows = WithTotal(page.Rows, page.Total);
                    rows.AddRange(page.Header.Notes.Select(x => new GuestReportCancelRowDTO { Label = x }));
                    return await ExportRowsAsync(kind, page.Header.FilterCodes, page.TotalRows, rows, "CancelNoShow", token);
                }

                case EGuestReportKind.StayLength:
                {
                    var page = await BuildStayAsync(ToStay(command), 1, 0, token);
                    var rows = WithTotal(page.Rows, page.Total);
                    rows.AddRange(page.Header.Notes.Select(x => new GuestReportStayRowDTO { Label = x }));
                    return await ExportRowsAsync(kind, page.Header.FilterCodes, page.TotalRows, rows, "StayLength", token);
                }

                case EGuestReportKind.ServiceUsage:
                {
                    var page = await BuildUsageAllAsync(ToUsage(command), ExportRowLimit, Over, token);
                    var rows = new List<GuestReportServiceUsageRowDTO>();
                    foreach (var row in page.Rows)
                    {
                        rows.Add(row);
                        rows.AddRange(row.Items.Select(i => new GuestReportServiceUsageRowDTO { ServiceName = "  · " + i.ProductName, Quantity = i.Quantity, Price = i.Price, ItemTotal = i.Total }));
                    }

                    if (page.Total is not null)
                        rows.Add(page.Total);
                    return await ExportRowsAsync(kind, page.Header.FilterCodes, page.TotalRows, rows, "ServiceUsage", token);
                }

                case EGuestReportKind.GuestPayments:
                {
                    var page = await BuildPaymentsAsync(ToPayment(command), 1, 0, true, null, token, ExportRowLimit, Over);
                    return await ExportRowsAsync(kind, page.Header.FilterCodes, page.TotalRows, PaymentExportRows(page), "GuestPayments", token);
                }

                case EGuestReportKind.Orders:
                {
                    var page = await BuildOrdersAsync(ToOrder(command), 1, 0, token, ExportRowLimit, Over);
                    var rows = WithTotal(page.Rows, page.Total);
                    rows.AddRange(page.Header.Notes.Select(x => new GuestReportOrderRowDTO { BookingReference = x, RoomCodes = string.Empty }));
                    return await ExportRowsAsync(kind, page.Header.FilterCodes, page.TotalRows, rows, "Orders", token);
                }

                default:
                    throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, nameof(command.Report));
            }
        }, ct);

    /// <inheritdoc />
    public Task<APIResponse<GuestReportPrintDTO>> Print(GuestReportOutputCommand command, CancellationToken ct = default)
        => RunAsync($"Print {command.Report}", async token =>
        {
            var kind = command.Report ?? throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, nameof(command.Report));
            GuestReportException Over() => new(GuestReportRules.CodePrintLimit, GuestReportRules.MsgLimit(PrintRowLimit));
            var print = new GuestReportPrintDTO { Report = (int)kind };
            int count;
            switch (kind)
            {
                case EGuestReportKind.GuestsByNationality:
                    print.Guests = await BuildGuestsAsync(ToRange(command), 1, 0, token);
                    (print.Header, count) = (print.Guests.Header, print.Guests.TotalRows);
                    break;
                case EGuestReportKind.CancelNoShow:
                    print.CancelNoShow = await BuildCancelAsync(ToCancel(command), 1, 0, token);
                    (print.Header, count) = (print.CancelNoShow.Header, print.CancelNoShow.TotalRows);
                    break;
                case EGuestReportKind.StayLength:
                    print.StayLength = await BuildStayAsync(ToStay(command), 1, 0, token);
                    (print.Header, count) = (print.StayLength.Header, print.StayLength.TotalRows);
                    break;
                case EGuestReportKind.ServiceUsage:
                    print.ServiceUsage = await BuildUsageAllAsync(ToUsage(command), PrintRowLimit, Over, token);
                    (print.Header, count) = (print.ServiceUsage.Header, print.ServiceUsage.TotalRows);
                    break;
                case EGuestReportKind.GuestPayments:
                    print.Payments = await BuildPaymentsAsync(ToPayment(command), 1, 0, true, null, token, PrintRowLimit, Over);
                    (print.Header, count) = (print.Payments.Header, print.Payments.TotalRows);
                    break;
                case EGuestReportKind.Orders:
                    print.Orders = await BuildOrdersAsync(ToOrder(command), 1, 0, token, PrintRowLimit, Over);
                    (print.Header, count) = (print.Orders.Header, print.Orders.TotalRows);
                    break;
                default:
                    throw new GuestReportException(GuestReportRules.CodeParamInvalid, GuestReportRules.MsgParamInvalid, nameof(command.Report));
            }

            if (count > PrintRowLimit)
                throw Over();
            await RequireOutputLogAsync("In", kind, print.Header.FilterCodes, count, token);
            return APIResponseWith<GuestReportPrintDTO>.StatusOk(print);
        }, ct);

    /// <summary>
    /// Hàm làm gì: F-15-17 với MỌI dòng cho Xuất / In: đọc lại với mốc mới (phần ngày D đọc lặp), KHÔNG đọc Ghi chú; trần tính cả dòng con sản phẩm (R-15-17-35, 36); hàng Tổng cộng từ chính các dòng đã đọc.
    /// Tác dụng phụ: chỉ đọc; vượt trần ⇒ ném <paramref name="overflow"/>.
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="cap">Trần dòng.</param>
    /// <param name="overflow">Lỗi vượt trần.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả đủ dòng.</returns>
    private async Task<GuestReportServiceUsagePageDTO> BuildUsageAllAsync(GuestReportServiceUsageQuery query, int cap, Func<GuestReportException> overflow, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = GuestReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate);
        var filter = await UsageFilterAsync(query, ct);
        var mark = await ReadMarkAsync(ct);
        var dataAt = Now();
        var items = await ReadLedgerAsync(filter, from, to, systemDate, mark, UsageSelect, x => x.Id, x => x.Total, cap, overflow, ct);
        var rows = await UsageRowsAsync(items, ct);
        var count = rows.Count + rows.Sum(x => x.Items.Count);
        if (count > cap)
            throw overflow();
        var mismatches = rows.Where(x => x.Mismatch is not null).ToList();
        var result = new GuestReportServiceUsagePageDTO
        {
            Rows = rows, TotalRows = count, PageIndex = 1, PageSize = 0, HasSystemDay = from <= systemDate && systemDate <= to, MismatchCount = mismatches.Count, MismatchAmount = mismatches.Sum(x => x.Mismatch ?? 0m),
            Mismatches = mismatches.Take(GuestReportRules.MaxMismatches).Select(x => new GuestReportMismatchDTO { TransactionId = x.Id, DateSystem = x.DateSystem ?? default, ServiceName = x.ServiceName ?? string.Empty, Amount = x.Mismatch ?? 0m }).ToList(),
            Total = new GuestReportServiceUsageRowDTO
            {
                ServiceName = GuestReportRules.LabelTotal, Count = rows.Count, Discount = rows.Sum(x => x.Discount), NetAmount = rows.Sum(x => x.NetAmount), ServiceCharge = rows.Sum(x => x.ServiceCharge),
                Tax = rows.Sum(x => x.Tax), Total = rows.Sum(x => x.Total), Mismatch = mismatches.Count == 0 ? null : mismatches.Sum(x => x.Mismatch ?? 0m),
            },
        };
        result.Header = await HeaderAsync(EGuestReportKind.ServiceUsage, UsageFilterText(query, from, to), systemDate, dataAt, mark, ct, await UsageShownTextAsync(query, from, to, ct));
        if (result.MismatchCount > 0)
            result.Header.Notes.Add($"Có {result.MismatchCount} dòng lệch Tổng cộng với Doanh thu thuần + Phí dịch vụ + Thuế (tổng lệch {FolioRules.FormatMoney(result.MismatchAmount)} đồng).");
        if (result.HasSystemDay)
            result.Header.Notes.Add(GuestReportRules.MsgProvisional(systemDate));
        return result;
    }

    /// <summary>
    /// Hàm làm gì: Xuất một báo cáo: kiểm trần trên số dòng (Xuất 50.000), ghi nhật ký TRƯỚC, rồi dựng tệp (bảng + hàng Tổng + dòng chú thích — GAPS G2). Tác dụng phụ: một dòng adm.Log + tệp trong bộ nhớ.
    /// </summary>
    /// <typeparam name="TRow">Kiểu dòng.</typeparam>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc (mã).</param>
    /// <param name="count">Số dòng dữ liệu (không tính hàng Tổng / chú thích).</param>
    /// <param name="rows">Dòng xuất.</param>
    /// <param name="folder">Thư mục cấu hình cột <c>Export/GuestReport/&lt;folder&gt;/export.json</c>.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    private async Task<APIResponse<ExportFileDto>> ExportRowsAsync<TRow>(EGuestReportKind kind, string filter, int count, List<TRow> rows, string folder, CancellationToken ct) where TRow : class
    {
        if (count > ExportRowLimit)
            throw new GuestReportException(GuestReportRules.CodeExportLimit, GuestReportRules.MsgLimit(ExportRowLimit));
        await RequireOutputLogAsync("Xuất", kind, filter, count, ct);
        return await _export.ExportRowsAsync(rows, $"{GuestReportRules.LogObject}/{folder}", "export", ct);
    }

    /// <summary>
    /// Hàm làm gì: ghi MỘT dòng nhật ký thao tác của lõi cho Xuất / In (R-15-14-34, 35): tên thao tác + mã truy vết M15-Fnn-EXPORT|PRINT + bộ lọc (ngày + MÃ + cờ) + số dòng; KHÔNG dữ liệu khách.
    /// Tác dụng phụ: một dòng adm.Log (lõi tự lưu); lỗi ⇒ ném LOG_FAILED (không tạo tệp, không mở bản in).
    /// </summary>
    /// <param name="operation">«Xuất» / «In».</param>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc.</param>
    /// <param name="count">Số dòng.</param>
    /// <param name="ct">Token huỷ.</param>
    private async Task RequireOutputLogAsync(string operation, EGuestReportKind kind, string filter, int count, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var trace = $"{GuestReportRules.TraceCode(kind)}-{(operation == "In" ? "PRINT" : "EXPORT")}";
        try
        {
            // Tên đối tượng = controller GuestReport (= GuestReportRules.LogObject); Id 0: báo cáo không có bản ghi riêng (module không sở hữu bảng).
            await _logService.AddLogAsync("GuestReport", 0, $"{operation} {GuestReportRules.ReportName(kind)} ({trace}): {filter}; {count} dòng");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không ghi được nhật ký thao tác {Trace}", trace);
            throw new GuestReportException(GuestReportRules.CodeLogFailed, GuestReportRules.MsgLogFailed);
        }
    }

    /// <summary>Hàm làm gì: mọi dòng + hàng Tổng cuối (R-15-17-24). Tác dụng phụ: không.</summary>
    /// <typeparam name="TRow">Kiểu dòng.</typeparam>
    /// <param name="rows">Dòng.</param>
    /// <param name="total">Hàng Tổng.</param>
    /// <returns>Danh sách mới.</returns>
    private static List<TRow> WithTotal<TRow>(IEnumerable<TRow> rows, TRow? total) where TRow : class
    {
        var list = rows.ToList();
        if (total is not null)
            list.Add(total);
        return list;
    }

    /// <summary>Hàm làm gì: khối tổng hợp F-15-14 thành dòng sau hàng Tổng của tệp Xuất (R-15-14-32). Tác dụng phụ: không.</summary>
    /// <param name="summary">Khối tổng hợp.</param>
    /// <returns>Dòng.</returns>
    private static IEnumerable<GuestReportGuestRowDTO> SummaryLines(GuestReportGuestSummaryDTO summary) =>
    [
        new() { Label = "Khách trong nước", Guests = summary.Domestic }, new() { Label = "Khách nước ngoài", Guests = summary.Foreign },
        new() { Label = GuestReportRules.LabelAnonymized, Guests = summary.Anonymized }, new() { Label = "Tổng số khách", Guests = summary.TotalGuests },
        new() { Label = "Phòng-đơn lưu trú chưa gán khách", Guests = summary.StaysWithoutGuest },
    ];

    /// <summary>Hàm làm gì: ba khối F-15-18 (theo hình thức · tiền mặt theo ca · giao dịch) thành dòng của MỘT trang tính (R-15-18-38; GAPS G2). Tác dụng phụ: không.</summary>
    /// <param name="page">Kết quả đủ dòng.</param>
    /// <returns>Dòng xuất.</returns>
    internal const string PaymentMethodsSection = "Theo hình thức thanh toán";

    internal const string PaymentShiftsSection = "Tiền mặt theo ca";

    internal static List<GuestReportPaymentExportRowDTO> PaymentExportRows(GuestReportPaymentPageDTO page)
    {
        const string methods = PaymentMethodsSection, shifts = PaymentShiftsSection, txs = "Giao dịch";
        var rows = page.Methods.Append(page.MethodTotal).OfType<GuestReportPaymentMethodRowDTO>().Select(x => new GuestReportPaymentExportRowDTO
        {
            Section = methods, Label = x.ServiceName, IsCash = x.IsCash, Payment = x.Payment, Deposit = x.Deposit, Refund = x.Refund, Receivable = x.Receivable, Amount = x.NetReceived,
        }).ToList();
        rows.AddRange(page.Shifts.Append(page.ShiftTotal).OfType<GuestReportShiftRowDTO>().Select(x => new GuestReportPaymentExportRowDTO
        {
            Section = shifts, Label = x.Label, CashIn = x.CashIn, CashOut = x.CashOut, Amount = x.NetCash,
        }));
        rows.AddRange(page.Header.Notes.Select(x => new GuestReportPaymentExportRowDTO { Section = shifts, Label = x }));
        rows.AddRange(page.Rows.Select(x => new GuestReportPaymentExportRowDTO
        {
            Section = txs, Label = x.BookingReference, DateSystem = x.DateSystem, CreatedDate = x.CreatedDate, RoomLabel = x.RoomLabel, GuestName = x.GuestName, ServiceName = x.ServiceName,
            PaymentKindLabel = x.PaymentKindLabel, Amount = x.Amount, PaymentRef = x.PaymentRef, ShiftLabel = x.ShiftLabel, TransactionKind = x.TransactionKind, CreatedUserName = x.CreatedUserName,
        }));
        return rows;
    }

    private static GuestReportRangeQuery ToRange(GuestReportOutputCommand c) => new() { FromDate = c.FromDate, ToDate = c.ToDate, ViewMode = c.ViewMode };

    private static GuestReportCancelQuery ToCancel(GuestReportOutputCommand c) => new() { FromDate = c.FromDate, ToDate = c.ToDate, ViewMode = c.ViewMode, BasisMode = c.BasisMode, RoomTypeIds = c.RoomTypeIds ?? [] };

    private static GuestReportStayQuery ToStay(GuestReportOutputCommand c) => new() { FromDate = c.FromDate, ToDate = c.ToDate, RoomTypeIds = c.RoomTypeIds ?? [] };

    private static GuestReportServiceUsageQuery ToUsage(GuestReportOutputCommand c) => new()
    {
        FromDate = c.FromDate, ToDate = c.ToDate, ServiceTypeIds = c.ServiceTypeIds ?? [], ServiceIds = c.ServiceIds ?? [], CreatedUserIds = c.CreatedUserIds ?? [], Keyword = c.Keyword, IncludeCancelled = c.IncludeCancelled,
    };

    private static GuestReportPaymentQuery ToPayment(GuestReportOutputCommand c) => new()
    {
        FromDate = c.FromDate, ToDate = c.ToDate, ServiceIds = c.ServiceIds ?? [], PaymentKinds = c.PaymentKinds ?? [], ShiftId = c.ShiftId, UnassignedShiftOnly = c.UnassignedShiftOnly, Keyword = c.Keyword,
        IncludeCancelled = c.IncludeCancelled,
    };

    private static GuestReportOrderQuery ToOrder(GuestReportOutputCommand c) => new()
    {
        FromDate = c.FromDate, ToDate = c.ToDate, BasisMode = c.BasisMode, OrderStatus = c.OrderStatus, PartnerIds = c.PartnerIds ?? [], RoomCode = c.RoomCode,
    };
}

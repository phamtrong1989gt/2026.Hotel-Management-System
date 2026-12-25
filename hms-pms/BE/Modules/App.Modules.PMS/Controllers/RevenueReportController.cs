using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API Báo cáo doanh thu (MOD-15 · F-15-01 Công suất, F-15-02 ADR, F-15-03 RevPAR, F-15-04 Doanh thu theo nhóm dịch vụ, F-15-08 Night Audit, F-15-13 Nguồn khách — module #46, A-124) — route
/// <c>api/main/RevenueReport</c>. F-15-11 Đối chiếu doanh thu và hoá đơn dùng hai quyền riêng <c>Reconciliation</c> / <c>ReconciliationExport</c>. Quyền theo <c>Controller/Action</c> ở SSO (A-09): xem ⇒ <c>Index</c>; hộp chi tiết / bảng giao dịch ⇒ <c>Detail</c>; <c>Export</c>; <c>Print</c>.
/// KHÔNG Thêm / Sửa / Xoá / Nhập (module chỉ đọc — R-15-01-2). <c>HotelId</c> KHÔNG do client gửi (suy từ vai trò — A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class RevenueReportController : BaseController<Transaction, IRevenueReportService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ Báo cáo doanh thu. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ Báo cáo doanh thu.</param>
    public RevenueReportController(IRevenueReportService service) : base(service)
    {
    }

    // ── READ (Index) ──

    /// <summary>Ngữ cảnh: D, mặc định ngày, trần, ô lọc.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<RevenueReportContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>Ô lọc Đối tác (M9).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetPartners")]
    public async Task<APIResponse<List<RevenueReportOptionDTO>>> GetPartners([FromQuery] RevenueReportPartnerQuery model, CancellationToken ct)
        => await Service.GetPartners(model, ct);

    /// <summary>Ngày đã đóng (M7).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetClosedDays")]
    public async Task<APIResponse<List<RevenueReportClosedDayDTO>>> GetClosedDays([FromQuery] RevenueReportPagedQuery model, CancellationToken ct)
        => await Service.GetClosedDays(model, ct);

    /// <summary>F-15-01 Công suất phòng (M1).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetOccupancy")]
    public async Task<APIResponse<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>>> GetOccupancy([FromQuery] RevenueReportOccupancyQuery model, CancellationToken ct)
        => await Service.GetOccupancy(model, ct);

    /// <summary>F-15-02 ADR (M3).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetAdr")]
    public async Task<APIResponse<RevenueReportPageDTO<RevenueReportAdrRowDTO>>> GetAdr([FromQuery] RevenueReportRangeQuery model, CancellationToken ct)
        => await Service.GetAdr(model, ct);

    /// <summary>F-15-03 RevPAR (M4).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetRevpar")]
    public async Task<APIResponse<RevenueReportPageDTO<RevenueReportRevparRowDTO>>> GetRevpar([FromQuery] RevenueReportRangeQuery model, CancellationToken ct)
        => await Service.GetRevpar(model, ct);

    /// <summary>F-15-04 Doanh thu theo nhóm dịch vụ (M5).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetServiceRevenue")]
    public async Task<APIResponse<RevenueReportPageDTO<RevenueReportServiceRowDTO>>> GetServiceRevenue([FromQuery] RevenueReportServiceQuery model, CancellationToken ct)
        => await Service.GetServiceRevenue(model, ct);

    /// <summary>F-15-08 Báo cáo Night Audit (M7).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetNightAudit")]
    public async Task<APIResponse<RevenueReportNightAuditDTO>> GetNightAudit([FromQuery] RevenueReportNightAuditQuery model, CancellationToken ct)
        => await Service.GetNightAudit(model, ct);

    /// <summary>F-15-13 Doanh thu và số đêm theo nguồn khách (M9).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetRevenueBySource")]
    public async Task<APIResponse<RevenueReportPageDTO<RevenueReportSourceRowDTO>>> GetRevenueBySource([FromQuery] RevenueReportSourceQuery model, CancellationToken ct)
        => await Service.GetRevenueBySource(model, ct);

    // ── DETAIL ──

    /// <summary>F-15-01 hộp chi tiết Phòng bán (M2).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetOccupancyDetail")]
    public async Task<APIResponse<List<RevenueReportOccupancyDetailRowDTO>>> GetOccupancyDetail([FromQuery] RevenueReportOccupancyDetailQuery model, CancellationToken ct)
        => await Service.GetOccupancyDetail(model, ct);

    /// <summary>F-15-04 hộp chi tiết giao dịch (M6).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetServiceRevenueDetail")]
    public async Task<APIResponse<List<RevenueReportTransactionRowDTO>>> GetServiceRevenueDetail([FromQuery] RevenueReportServiceDetailQuery model, CancellationToken ct)
        => await Service.GetServiceRevenueDetail(model, ct);

    /// <summary>F-15-08 bảng giao dịch (M7).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetNightAuditTransactions")]
    public async Task<APIResponse<List<RevenueReportTransactionRowDTO>>> GetNightAuditTransactions([FromQuery] RevenueReportNightAuditTransactionQuery model, CancellationToken ct)
        => await Service.GetNightAuditTransactions(model, ct);

    // ── F-15-11 (quyền riêng — có số liệu hoá đơn) ──

    /// <summary>F-15-11 Đối chiếu doanh thu và hoá đơn (M8).</summary>
    [AuthorizePermission("Reconciliation")]
    [HttpGet("GetReconciliation")]
    public async Task<APIResponse<RevenueReportReconciliationDTO>> GetReconciliation([FromQuery] RevenueReportReconciliationQuery model, CancellationToken ct)
        => await Service.GetReconciliation(model, ct);

    /// <summary>F-15-11 Xuất Excel hai trang tính.</summary>
    [AuthorizePermission("ReconciliationExport")]
    [HttpPost("ExportReconciliation")]
    public async Task<IActionResult> ExportReconciliation([FromBody] RevenueReportReconciliationExportCommand model, CancellationToken ct)
    {
        var result = await Service.ExportReconciliation(model, ct);
        return result.Status && result.Data is { } file
            ? File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName)
            : Ok(result);
    }

    // ── EXPORT / PRINT ──

    /// <summary>Xuất Excel báo cáo đang xem (LF-M15-02).</summary>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] RevenueReportOutputCommand model, CancellationToken ct)
    {
        var result = await Service.Export(model, ct);
        return result.Status && result.Data is { } file
            ? File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName)
            : Ok(result);
    }

    /// <summary>In báo cáo đang xem (LF-M15-02): đầu báo cáo + mọi dòng.</summary>
    [AuthorizePermission("Print")]
    [HttpPost("Print")]
    public async Task<APIResponse<RevenueReportPrintDTO>> Print([FromBody] RevenueReportOutputCommand model, CancellationToken ct)
        => await Service.Print(model, ct);

    /// <summary>In báo cáo đang xem ra PDF (Report Service). Cùng quyền, trần dòng và nhật ký với <see cref="Print"/>. Tệp nằm trong phản hồi JSON để đi qua lớp mã hoá (không trả tệp thô).</summary>
    [AuthorizePermission("Print")]
    [HttpPost("PrintPdf")]
    public async Task<APIResponse<ExportFileDto>> PrintPdf([FromBody] RevenueReportOutputCommand model, [FromServices] IPmsReportPrinter printer, CancellationToken ct)
    {
        var print = await Service.Print(model, ct);
        if (!print.Status || print.Data is not { } data) return APIResponseWith<ExportFileDto>.WithMessage(false, print.Message);
        return await printer.RenderAsync(() => PmsReportDocuments.Revenue(data, model, printer.Fields), "BaoCaoDoanhThu", ct);
    }

    /// <summary>
    /// Xem báo cáo đang xem trên trình duyệt (viewer). Cùng quyền, trần dòng, nhật ký và nội dung với <see cref="PrintPdf"/> — người xem in / tải PDF được từ đó nên tính là một lần In.
    /// Tải Excel / Word từ viewer cần thêm quyền <c>Export</c> (như <see cref="Export"/>).
    /// </summary>
    [AuthorizePermission("Print")]
    [HttpPost("ViewPdf")]
    public async Task<APIResponse<ReportViewSession>> ViewPdf([FromBody] RevenueReportOutputCommand model, [FromServices] IPmsReportPrinter printer,
        [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
    {
        var print = await Service.Print(model, ct);
        if (!print.Status || print.Data is not { } data) return APIResponseWith<ReportViewSession>.WithMessage(false, print.Message);
        var office = PermissionFilter.Holds(HttpContext, users, "RevenueReport", "Export");
        return await printer.ViewAsync(() => PmsReportDocuments.Revenue(data, model, printer.Fields), "BaoCaoDoanhThu", office, ct);
    }
}

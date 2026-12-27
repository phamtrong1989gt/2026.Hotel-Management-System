using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Khai báo lưu trú (MOD-07 · F-07-01, 02, 03, 04, 06, 07 — module #37), route <c>api/main/Declaration</c>. Mỗi action ĐÚNG MỘT quyền (R67 / R73; SSO — script sso-108).
/// KHÔNG tham số <c>HotelId</c> (A-83); KHÔNG Create / Edit / Delete (R-07-01-49).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class DeclarationController : BaseController<StayDeclaration, IDeclarationService>
{
    private const string XmlMime = "application/xml";
    private const string NoStore = "no-store";
    private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ khai báo. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ khai báo.</param>
    public DeclarationController(IDeclarationService service) : base(service)
    {
    }

    // ── F-07-01 ──

    /// <summary>Lưới M1 (R-07-01-36…42).</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchPaged([FromQuery] DeclarationSearchCommand model, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;   // dữ liệu cá nhân (số giấy tờ đã che, R-03-03-20) — không đệm ở trình duyệt / proxy
        return await Service.SearchPagedAsync(model, ct);
    }

    /// <summary>Hàng chip trạng thái của M1.</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EStayDeclarationStatus>>>> Count([FromQuery] DeclarationSearchCommand model, CancellationToken ct)
        => await Service.CountAsync(model, ct);

    /// <summary>Thẻ đếm quá hạn toàn khách sạn (R-07-04-15, 18).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thẻ đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetOverdueCounts")]
    public async Task<APIResponse<DeclarationOverdueCountsDTO>> GetOverdueCounts(CancellationToken ct)
        => await Service.GetOverdueCountsAsync(ct);

    /// <summary>Giá trị mặc định của bộ lọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giá trị mặc định.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFilterDefaults")]
    public async Task<APIResponse<DeclarationFilterDefaultsDTO>> GetFilterDefaults(CancellationToken ct)
        => await Service.GetFilterDefaultsAsync(ct);

    /// <summary>Chi tiết hồ sơ (M2).</summary>
    /// <param name="id">Mã hồ sơ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<DeclarationDetailDTO>> GetById(int id, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;   // phản hồi có số giấy tờ nguyên văn — không đệm ở trình duyệt / proxy
        return await Service.GetByIdAsync(id, ct);
    }

    /// <summary>Lịch sử của một hồ sơ (con 1-N, R88).</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang lịch sử.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchHistory")]
    public async Task<APIResponse<List<DeclarationHistoryDTO>>> SearchHistory([FromQuery] DeclarationHistorySearchCommand model, CancellationToken ct)
        => await Service.SearchHistoryAsync(model, ct);

    /// <summary>Làm mới dữ liệu (K44 — R-07-01-37). Quyền Index [AI-PROPOSED — decisions #8].</summary>
    /// <param name="model">Lệnh làm mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bốn số.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("Refresh")]
    public async Task<APIResponse<DeclarationRefreshResultDTO>> Refresh([FromBody] DeclarationRefreshCommand model, CancellationToken ct)
        => await Service.RefreshAsync(model, ct);

    // ── F-07-02 ──

    /// <summary>Lưới hồ sơ đủ điều kiện xuất (M4).</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchExportable")]
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchExportable([FromQuery] DeclarationSearchCommand model, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;   // dữ liệu cá nhân (số giấy tờ đã che, R-03-03-20) — không đệm ở trình duyệt / proxy
        return await Service.SearchExportableAsync(model, ct);
    }

    /// <summary>Lưới lô đã xuất (M4).</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang lô.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchExports")]
    public async Task<APIResponse<List<DeclarationExportBatchDTO>>> SearchExports([FromQuery] DeclarationExportSearchCommand model, CancellationToken ct)
        => await Service.SearchExportsAsync(model, ct);

    /// <summary>Xác nhận xuất file khai báo (K45).</summary>
    /// <param name="model">Lệnh xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả xuất.</returns>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<APIResponse<DeclarationExportResultDTO>> Export([FromBody] DeclarationExportCommand model, CancellationToken ct)
        => await Service.ExportAsync(model, ct);

    /// <summary>Tải file của lô (R-07-02-22).</summary>
    /// <param name="id">Mã lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp XML hoặc phản hồi lỗi.</returns>
    [AuthorizePermission("Export")]
    [HttpGet("DownloadExport/{id}")]
    public async Task<IActionResult> DownloadExport(int id, CancellationToken ct)
    {
        var result = await Service.DownloadExportAsync(id, ct);
        Response.Headers.CacheControl = NoStore;
        return result.Status && result.Data is { } file ? File(file.Content, XmlMime, file.FileName) : Ok(result);
    }

    // ── F-07-03 ──

    /// <summary>Lưới hồ sơ cần xử lý (M7).</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchProcessing")]
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchProcessing([FromQuery] DeclarationSearchCommand model, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;   // dữ liệu cá nhân (số giấy tờ đã che, R-03-03-20) — không đệm ở trình duyệt / proxy
        return await Service.SearchProcessingAsync(model, ct);
    }

    /// <summary>Xác nhận đã khai báo (K46).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Confirm")]
    [HttpPost("Confirm")]
    public async Task<APIResponse<DeclarationProcessResultDTO>> Confirm([FromBody] DeclarationProcessCommand model, CancellationToken ct)
        => await Service.ConfirmAsync(model, ct);

    /// <summary>Báo lỗi (K47).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("ReportError")]
    [HttpPost("ReportError")]
    public async Task<APIResponse<DeclarationProcessResultDTO>> ReportError([FromBody] DeclarationProcessCommand model, CancellationToken ct)
        => await Service.ReportErrorAsync(model, ct);

    /// <summary>Thử lại (K48).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Retry")]
    [HttpPost("Retry")]
    public async Task<APIResponse<DeclarationProcessResultDTO>> Retry([FromBody] DeclarationProcessCommand model, CancellationToken ct)
        => await Service.RetryAsync(model, ct);

    /// <summary>Khai báo lại (K49).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Redeclare")]
    [HttpPost("Redeclare")]
    public async Task<APIResponse<DeclarationProcessResultDTO>> Redeclare([FromBody] DeclarationProcessCommand model, CancellationToken ct)
        => await Service.RedeclareAsync(model, ct);

    // ── F-07-04 · F-07-06 ──

    /// <summary>Lưới Nhắc khai báo quá hạn (M12).</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchOverdue")]
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchOverdue([FromQuery] DeclarationOverdueSearchCommand model, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;   // dữ liệu cá nhân (số giấy tờ đã che, R-03-03-20) — không đệm ở trình duyệt / proxy
        return await Service.SearchOverdueAsync(model, ct);
    }

    /// <summary>Ba thẻ dữ liệu cá nhân (M13…M15).</summary>
    /// <param name="model">Lệnh tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPersonalData")]
    public async Task<APIResponse<List<DeclarationPersonalDataItemDTO>>> SearchPersonalData([FromQuery] DeclarationPersonalDataSearchCommand model, CancellationToken ct)
        => await Service.SearchPersonalDataAsync(model, ct);

    // ── F-07-07 ──

    /// <summary>Danh sách khách lưu trú — Xem (M16).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchGuestList")]
    public async Task<APIResponse<List<DeclarationGuestListRowDTO>>> SearchGuestList([FromQuery] DeclarationGuestListCommand model, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;   // R-07-07-3
        return await Service.SearchGuestListAsync(model, ct);
    }

    /// <summary>Danh sách khách lưu trú — Xuất Excel.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp xlsx hoặc phản hồi lỗi.</returns>
    [AuthorizePermission("Export")]
    [HttpPost("ExportGuestList")]
    public async Task<IActionResult> ExportGuestList([FromBody] DeclarationGuestListCommand model, CancellationToken ct)
    {
        var result = await Service.ExportGuestListAsync(model, ct);
        Response.Headers.CacheControl = NoStore;
        return result.Status && result.Data is { } file ? File(file.Content, XlsxMime, file.FileName) : Ok(result);
    }

    /// <summary>Danh sách khách lưu trú — dữ liệu bản in.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu in.</returns>
    [AuthorizePermission("Export")]
    [HttpPost("PrintGuestList")]
    public async Task<APIResponse<DeclarationGuestListPrintDTO>> PrintGuestList([FromBody] DeclarationGuestListCommand model, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;
        return await Service.PrintGuestListAsync(model, ct);
    }

    /// <summary>Danh sách khách lưu trú ra PDF: cùng dữ liệu, cùng quyền và cùng dòng nhật ký «In» với <c>PrintGuestList</c>.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="printer">Dựng PDF.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp.</returns>
    [AuthorizePermission("Export")]
    [HttpPost("PrintGuestListPdf")]
    public async Task<APIResponse<ExportFileDto>> PrintGuestListPdf([FromBody] DeclarationGuestListCommand model, [FromServices] IPmsReportPrinter printer, CancellationToken ct)
    {
        Response.Headers.CacheControl = NoStore;
        var print = await Service.PrintGuestListAsync(model, ct);
        if (!print.Status || print.Data is not { } data)
            return APIResponseWith<ExportFileDto>.WithMessage(false, print.Message);
        return await printer.RenderAsync(() => PmsReportDocuments.GuestList(data), "DanhSachKhachLuuTru", ct);
    }
}

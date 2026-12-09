using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Danh mục ca (<see cref="ShiftDefinition"/>; MOD-10 · F-10-09, module #25) — route <c>api/main/ShiftDefinition</c>, 11 endpoint (≤ 25): đọc ×4 (Index) · ghi ×4 (Create · Edit · Deactivate · Reactivate) · Export · ImportTemplate · Import.
/// KHÔNG có action xoá (R-10-09-3) và KHÔNG hàng loạt: mỗi lệnh ghi mang <c>RequestId</c> + <c>ExpectedUpdatedDate</c> riêng (R-10-09-15 / 16). Quyền: mỗi action ĐÚNG MỘT quyền (R67 / R73) — quyền RIÊNG <c>Create</c> / <c>Deactivate</c> / <c>Reactivate</c> qua tên action <c>*ShiftDefinition</c> (cùng khuôn <c>CreateRoomBlock</c>).
/// <c>HotelId</c> KHÔNG có ở bất kỳ tham số nào — máy chủ suy từ vai trò (A-83); ca của khách sạn khác ⇒ 403.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ShiftDefinitionController : BaseController<ShiftDefinition, IShiftDefinitionService>
{
    private readonly IExportService _exportService;

    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ ca; <paramref name="exportService"/> — dịch vụ xuất Excel của lõi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ ca.</param>
    /// <param name="exportService">Dịch vụ xuất Excel.</param>
    public ShiftDefinitionController(IShiftDefinitionService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách ca phân trang (R-10-09-21): lọc Tên / Trạng thái, sắp, đếm tổng ở máy chủ.</summary>
    /// <param name="model">Bộ lọc + phân trang / sắp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang ca.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ShiftDefinitionDTO>>> SearchPaged([FromQuery] ShiftDefinitionSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: Tất cả · Đang dùng · Ngừng dùng kèm số đếm.</summary>
    /// <param name="model">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] ShiftDefinitionCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp lại MỘT ca mới nhất trước khi mở hộp Sửa (kèm <c>UsedCount</c>).</summary>
    /// <param name="id">Id ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ShiftDefinitionDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Thứ tự điền sẵn của hộp THÊM (lớn nhất + 1).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetNextOrder")]
    public async Task<APIResponse<ShiftDefinitionNextOrderDTO>> GetNextOrder(CancellationToken ct)
        => await Service.GetNextOrder(ct);

    // ──────────────────────────────────────────
    // ── WRITE (mọi lệnh mang RequestId — R-10-09-15)
    // ──────────────────────────────────────────

    /// <summary>Thêm ca — quyền RIÊNG <c>Create</c> (tên action khác bảng R67).</summary>
    /// <param name="value">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca vừa ghi hoặc kết quả CŨ của cùng <c>RequestId</c>.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("CreateShiftDefinition")]
    public async Task<APIResponse<ShiftDefinitionSaveResultDTO>> CreateShiftDefinition([FromBody] CreateShiftDefinitionCommand value, CancellationToken ct)
        => await Service.CreateShiftDefinition(value, ct);

    /// <summary>Sửa ca — khoá lạc quan <c>ExpectedUpdatedDate</c>, xác nhận <c>ConfirmUsed</c>.</summary>
    /// <param name="value">Lệnh sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca sau khi sửa hoặc kết quả CŨ của cùng <c>RequestId</c>.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<ShiftDefinitionSaveResultDTO>> Edit([FromBody] EditShiftDefinitionCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Ngừng dùng ca — quyền RIÊNG <c>Deactivate</c>; không hộp xác nhận.</summary>
    /// <param name="value">Lệnh (Id, <c>ExpectedUpdatedDate</c>, <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca sau khi ghi hoặc kết quả CŨ của cùng <c>RequestId</c>.</returns>
    [AuthorizePermission("Deactivate")]
    [HttpPost("DeactivateShiftDefinition")]
    public async Task<APIResponse<ShiftDefinitionSaveResultDTO>> DeactivateShiftDefinition([FromBody] SetShiftDefinitionActiveCommand value, CancellationToken ct)
        => await Service.DeactivateShiftDefinition(value, ct);

    /// <summary>Dùng lại ca — quyền RIÊNG <c>Reactivate</c>; không hộp xác nhận.</summary>
    /// <param name="value">Lệnh (Id, <c>ExpectedUpdatedDate</c>, <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca sau khi ghi hoặc kết quả CŨ của cùng <c>RequestId</c>.</returns>
    [AuthorizePermission("Reactivate")]
    [HttpPost("ReactivateShiftDefinition")]
    public async Task<APIResponse<ShiftDefinitionSaveResultDTO>> ReactivateShiftDefinition([FromBody] SetShiftDefinitionActiveCommand value, CancellationToken ct)
        => await Service.ReactivateShiftDefinition(value, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (prep-prompt mục 5)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách ca theo bộ lọc / thứ tự đang sắp; cột «Người tạo» / <c>UsedCount</c> qua <c>IExportRowsEnricher</c> (lessons #11).</summary>
    /// <param name="request">Yêu cầu xuất (bộ lọc hoặc SelectedIds).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<ShiftDefinitionSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<ShiftDefinition, ShiftDefinitionDTO, ShiftDefinitionSearchPagedCommand>(
                request, Service, module: "ShiftDefinition", action: "export", ct: ct));

    /// <summary>Tải mẫu nhập Excel (bốn cột Tên · Giờ bắt đầu · Giờ kết thúc · Thứ tự).</summary>
    /// <param name="excel">Bộ dựng mẫu Excel của lõi.</param>
    /// <param name="import">Bộ nhập ca (khoá = tên controller).</param>
    /// <param name="users">Nguồn quyền theo (tài khoản, vai trò, đơn vị) — kiểm THÊM quyền <c>Create</c>.</param>
    /// <param name="audit">Nhật ký an toàn — ghi MỘT dòng khi từ chối.</param>
    /// <returns>Tệp mẫu xlsx; thiếu quyền <c>ShiftDefinition/Create</c> ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Nhập Excel = THÊM ca ⇒ đòi quyền RIÊNG <c>Create</c> (A-140, dev «chốt hết theo đề xuất»). Bảng R67 của khung (probe <c>r67-permission.awk</c>) buộc thuộc tính <c>Import</c> / <c>ImportTemplate</c> = <c>Edit</c>
    /// và gate <c>ControllerAuthCoverageTests</c> cấm hai <c>[AuthorizePermission]</c> trên một action ⇒ giữ <c>Edit</c> ở thuộc tính và kiểm THÊM <c>Create</c> trong thân bằng chốt lõi <see cref="ExportPermissionGuard.DeniedUnlessHolds"/>
    /// (cùng nguồn quyền + cùng công thức băm với bộ lọc): người chỉ có Edit (sửa ca) KHÔNG thêm ca được bằng đường Nhập.
    /// </remarks>
    [AuthorizePermission("Edit")]   // R67 — Import / ImportTemplate ⇒ Edit (bảng khung); quyền Create kiểm THÊM trong thân (A-140)
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices("ShiftDefinition")] IImportService import,
        [FromServices] IAuthorizedUserResolver users, [FromServices] IAuditLogger audit)
    {
        if (ExportPermissionGuard.DeniedUnlessHolds(this, users, audit, RoleController, nameof(ImportTemplate), CreatePermission, ImportNeedsCreateReason) is { } denied)
            return denied;
        return ImportResultHelper.Template(excel, import);
    }

    /// <summary>Nhập Excel: <c>dryRun = true</c> kiểm cả tệp không ghi, <c>false</c> ghi từng dòng hợp lệ qua <c>CreateShiftDefinition</c>.</summary>
    /// <param name="file">Tệp xlsx.</param>
    /// <param name="dryRun">Chạy thử hay không.</param>
    /// <param name="import">Bộ nhập ca (khoá = tên controller).</param>
    /// <param name="users">Nguồn quyền theo (tài khoản, vai trò, đơn vị) — kiểm THÊM quyền <c>Create</c>.</param>
    /// <param name="audit">Nhật ký an toàn — ghi MỘT dòng khi từ chối.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập theo từng dòng; thiếu quyền <c>ShiftDefinition/Create</c> ⇒ 403, KHÔNG đọc tệp, KHÔNG ghi.</returns>
    /// <remarks>[Rule] Như <see cref="ImportTemplate"/>: thuộc tính <c>Edit</c> (R67) + kiểm THÊM <c>Create</c> trong thân TRƯỚC khi đọc tệp (A-140).</remarks>
    [AuthorizePermission("Edit")]   // R67 — bảng khung; quyền Create kiểm THÊM trong thân (A-140)
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<ActionResult<APIResponse<ImportResultDTO>>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices("ShiftDefinition")] IImportService import,
        [FromServices] IAuthorizedUserResolver users, [FromServices] IAuditLogger audit, CancellationToken ct)
    {
        if (ExportPermissionGuard.DeniedUnlessHolds(this, users, audit, RoleController, nameof(Import), CreatePermission, ImportNeedsCreateReason) is ActionResult denied)
            return denied;
        return await ImportResultHelper.Import(import, file, dryRun, ct);
    }

    /// <summary>Mã màn (adm.RoleController) của quyền kiểm thêm — trùng tên controller (script sso-077).</summary>
    public const string RoleController = "ShiftDefinition";

    /// <summary>Quyền RIÊNG mà Nhập Excel đòi thêm (Nhập = Thêm ca — A-140).</summary>
    public const string CreatePermission = "Create";

    /// <summary>Câu lý do ghi nhật ký an toàn khi từ chối Nhập.</summary>
    private const string ImportNeedsCreateReason = "Nhập Excel danh mục ca cần thêm quyền ShiftDefinition/Create";
}

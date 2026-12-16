using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Hoá đơn điện tử (<see cref="EInvoice"/>; MOD-09 · F-09-01, 02, 03 — module #34, A-144) — route <c>api/main/EInvoice</c>, 24 endpoint (≤ 25 — R35).
/// Quyền (DEV CHỐT 7, tệp luồng §3, R67): đọc Index / Detail / Export; K37 <c>CreateDraft</c> (lập + thao tác con: dựng thử, tìm người mua, sửa, kiểm tra, lấy số giấy tờ, xem trước, nháp quan hệ) ·
/// K38 <c>DeleteDraft</c> · K39 <c>Sign</c> · K40 <c>Issue</c> (+ thử lại, đối soát, ký và phát hành [AI-PROPOSED]) · K41 <c>CancelSigned</c> · K42 <c>CancelIssued</c>. Mọi lệnh ghi mang <c>RequestId</c> (DC-08).
/// KHÔNG Create / Edit / Delete chuẩn, KHÔNG Import (DEV CHỐT 6). Không tham số <c>HotelId</c> (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class EInvoiceController : BaseController<EInvoice, IEInvoiceService>
{
    private readonly IExportService _exportService;
    private readonly IEInvoiceTaxLookupService _taxLookup;

    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: dịch vụ hoá đơn, dịch vụ xuất Excel của lõi. Trả về: không.</summary>
    /// <param name="service">Dịch vụ hoá đơn.</param>
    /// <param name="exportService">Dịch vụ xuất Excel.</param>
    /// <param name="taxLookup">Tra cứu mã số thuế (#41).</param>
    public EInvoiceController(IEInvoiceService service, IExportService exportService, IEInvoiceTaxLookupService taxLookup) : base(service)
    {
        _exportService = exportService;
        _taxLookup = taxLookup;
    }

    // ── ĐỌC ──

    /// <summary>Danh sách hoá đơn theo nhóm (M1 / M6 / M8).</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<EInvoiceListItemDTO>>> SearchPaged([FromQuery] EInvoiceSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Chip trạng thái.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EInvoiceStatus>>>> Count([FromQuery] EInvoiceSearchPagedCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Ngữ cảnh màn (ngày hệ thống, thiết lập, cấu hình + khả năng bộ chuyển đổi).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<EInvoiceContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>Bill (M2 / M3 / bill điều chỉnh).</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bill.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchBills")]
    public async Task<APIResponse<List<EInvoiceBillDTO>>> SearchBills([FromQuery] EInvoiceBillSearchCommand model, CancellationToken ct)
        => await Service.SearchBills(model, ct);

    /// <summary>Dựng thử nháp (thao tác con K37, chỉ đọc).</summary>
    /// <param name="model">Bill + gộp dòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dựng thử.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpPost("PrepareDraft")]
    public async Task<APIResponse<EInvoiceDraftPreviewDTO>> PrepareDraft([FromBody] EInvoicePrepareDraftCommand model, CancellationToken ct)
        => await Service.PrepareDraft(model, ct);

    /// <summary>
    /// Tra cứu người mua theo mã số thuế (thao tác con K37, #41) — máy chủ gọi nguồn đã cấu hình. Mỗi lần gọi có thể phát tới mười cuộc gọi ra ngoài ⇒ chính sách khung <c>read-user</c>
    /// (30 lần / phút / TÀI KHOẢN / endpoint, 429 khi vượt); tổng thời gian một lần tra cứu còn bị chặn ở dịch vụ (20 giây).
    /// </summary>
    /// <param name="model">Mã số thuế.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thông tin tìm được.</returns>
    [EnableRateLimiting("read-user")]
    [AuthorizePermission("CreateDraft")]
    [HttpPost("LookupTaxCode")]
    public async Task<APIResponse<EInvoiceTaxLookupResultDTO>> LookupTaxCode([FromBody] LookupEInvoiceTaxCodeCommand model, CancellationToken ct)
        => await _taxLookup.LookupAsync(model, ct);

    /// <summary>Tìm người mua (đối tác / khách).</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Người mua.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpGet("SearchBuyers")]
    public async Task<APIResponse<List<EInvoiceBuyerOptionDTO>>> SearchBuyers([FromQuery] EInvoiceBuyerSearchCommand model, CancellationToken ct)
        => await Service.SearchBuyers(model, ct);

    /// <summary>Chi tiết hoá đơn (có dữ liệu cá nhân người mua — quyền Detail).</summary>
    /// <param name="id">Mã.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<EInvoiceDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Xuất Excel danh sách (DEV CHỐT 6); THÊM quyền đọc Index trong thân (ExportPermissionGuard — lõi 7.2.2).</summary>
    /// <param name="request">Bộ lọc hoặc dòng chọn.</param>
    /// <param name="users">Nguồn quyền.</param>
    /// <param name="audit">Nhật ký an toàn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<EInvoiceSearchPagedCommand> request, [FromServices] IAuthorizedUserResolver users, [FromServices] IAuditLogger audit, CancellationToken ct = default)
    {
        var denied = ExportPermissionGuard.DeniedUnlessHolds(this, users, audit, "EInvoice", nameof(Export), "Index");
        if (denied is not null)
            return denied;
        return ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<EInvoice, EInvoiceListItemDTO, EInvoiceSearchPagedCommand>(request, Service, module: "EInvoice", action: "export", ct: ct));
    }

    // ── F-09-01 ──

    /// <summary>K37 — lập nháp.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpPost("CreateDraft")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> CreateDraft([FromBody] CreateEInvoiceDraftCommand model, CancellationToken ct)
        => await Service.CreateDraft(model, ct);

    /// <summary>Sửa nháp (thao tác con K37).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpPost("EditDraft")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> EditDraft([FromBody] EditEInvoiceDraftCommand model, CancellationToken ct)
        => await Service.EditDraft(model, ct);

    /// <summary>K38 — xoá nháp.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("DeleteDraft")]
    [HttpPost("DeleteDraft")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> DeleteDraft([FromBody] DeleteEInvoiceDraftCommand model, CancellationToken ct)
        => await Service.DeleteDraft(model, ct);

    /// <summary>Kiểm tra nháp (thao tác con K37) — POST + RequestId vì có thể xoá cờ Cần kiểm lại (review vòng 1 mục 14).</summary>
    /// <param name="model">Mã hoá đơn + RequestId.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Vướng.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpPost("Validate")]
    public async Task<APIResponse<EInvoiceValidationDTO>> Validate([FromBody] EInvoiceValidateCommand model, CancellationToken ct)
        => await Service.Validate(model, ct);

    /// <summary>Lấy số giấy tờ của khách (thao tác con K37, VW-18).</summary>
    /// <param name="model">Khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số + loại.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpGet("LoadIdCard")]
    public async Task<APIResponse<EInvoiceIdCardDTO>> LoadIdCard([FromQuery] EInvoiceIdCardQuery model, CancellationToken ct)
        => await Service.LoadIdCard(model, ct);

    /// <summary>Xem trước nháp (PDF trong bộ nhớ, không lưu).</summary>
    /// <param name="id">Mã.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>PDF hoặc lỗi.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpGet("PreviewDraft/{id}")]
    public async Task<IActionResult> PreviewDraft(int id, CancellationToken ct)
    {
        var result = await Service.PreviewDraft(id, ct);
        return result.Status && result.Data is { Content.Length: > 0 } file
            ? File(file.Content, "application/pdf")
            : BadRequest(result);
    }

    // ── F-09-02 ──

    /// <summary>K39 — ký.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Sign")]
    [HttpPost("Sign")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> Sign([FromBody] EInvoiceSignCommand model, CancellationToken ct)
        => await Service.Sign(model, ct);

    /// <summary>Ký và phát hành một thao tác (OneStep).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="users">Nguồn quyền — kiểm THÊM quyền Sign.</param>
    /// <param name="audit">Nhật ký an toàn — một dòng khi từ chối.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả (thiếu quyền Sign ⇒ HTTP 403 + <c>X-Error-Code: ACTION_DENIED</c>, Status false).</returns>
    /// <remarks>Q1 (review vòng 1, điều phối áp fail-closed — decisions #22): thuộc tính giữ <c>Issue</c> (một AuthorizePermission / action — R73), quyền <c>Sign</c> kiểm THÊM trong thân bằng chốt lõi
    /// <see cref="ExportPermissionGuard.DeniedUnlessHolds"/> (thiếu ⇒ 403 ACTION_DENIED + một dòng nhật ký từ chối; mã HTTP 403 tự đặt vì action trả <see cref="APIResponse{T}"/>).
    /// <para>KHÔNG trả <see cref="IActionResult"/>: lớp mã hoá của lõi (<c>ApiEncryptionMiddleware.ReturnsRawActionResult</c>) coi action trả IActionResult là kết quả THÔ và bỏ qua giải mã thân yêu cầu ⇒
    /// phong bì mã hoá của FE bị bind thành lệnh rỗng ⇒ 400 «Hoá đơn / Mã yêu cầu không được để trống» (lỗi thật bắt được khi chạy «Ký và phát hành» trên màn, 2026-12-16).
    /// Vì vậy dùng <see cref="APIResponse{T}"/> như mọi lệnh ghi khác; mã 403 tự đặt, header <c>X-Error-Code</c> do chốt lõi đặt (cùng giá trị <see cref="PermissionFilter.Denied"/>).</para></remarks>
    [AuthorizePermission("Issue")]
    [HttpPost("SignIssue")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> SignIssue([FromBody] EInvoiceSignCommand model, [FromServices] IAuthorizedUserResolver users, [FromServices] IAuditLogger audit, CancellationToken ct)
    {
        // Chốt lõi làm đủ ba việc (kiểm quyền · một dòng nhật ký từ chối · header ACTION_DENIED); ở đây chỉ thêm mã HTTP 403 vì action không trả IActionResult.
        if (ExportPermissionGuard.DeniedUnlessHolds(this, users, audit, "EInvoice", nameof(SignIssue), "Sign", "Ký và phát hành cần thêm quyền EInvoice/Sign") is not null)
        {
            HttpContext.Response.StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden;
            return new APIResponse<EInvoiceWriteResultDTO> { Status = false, Message = "Ký và phát hành cần thêm quyền Ký hoá đơn" };
        }
        return await Service.SignIssue(model, ct);
    }

    /// <summary>K40 — phát hành / thử lại.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Issue")]
    [HttpPost("Issue")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> Issue([FromBody] EInvoiceIssueCommand model, CancellationToken ct)
        => await Service.Issue(model, ct);

    /// <summary>Đối soát (thao tác con K40).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Issue")]
    [HttpPost("Reconcile")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> Reconcile([FromBody] EInvoiceReconcileCommand model, CancellationToken ct)
        => await Service.Reconcile(model, ct);

    /// <summary>K41 — huỷ hoá đơn đã ký.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("CancelSigned")]
    [HttpPost("CancelSigned")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> CancelSigned([FromBody] CancelSignedEInvoiceCommand model, CancellationToken ct)
        => await Service.CancelSigned(model, ct);

    // ── F-09-03 ──

    /// <summary>K37 — lập nháp điều chỉnh.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpPost("CreateAdjustment")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> CreateAdjustment([FromBody] CreateEInvoiceRelationCommand model, CancellationToken ct)
        => await Service.CreateAdjustment(model, ct);

    /// <summary>K37 — lập nháp thay thế.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpPost("CreateReplacement")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> CreateReplacement([FromBody] CreateEInvoiceRelationCommand model, CancellationToken ct)
        => await Service.CreateReplacement(model, ct);

    /// <summary>Sửa nháp điều chỉnh (thao tác con K37).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("CreateDraft")]
    [HttpPost("EditAdjustment")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> EditAdjustment([FromBody] EditEInvoiceAdjustmentCommand model, CancellationToken ct)
        => await Service.EditAdjustment(model, ct);

    /// <summary>K42 — huỷ hoá đơn đã phát hành.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("CancelIssued")]
    [HttpPost("CancelIssued")]
    public async Task<APIResponse<EInvoiceWriteResultDTO>> CancelIssued([FromBody] CancelIssuedEInvoiceCommand model, CancellationToken ct)
        => await Service.CancelIssued(model, ct);
}

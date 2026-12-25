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
/// Khiếu nại và đền bù (<see cref="Complaint"/>; MOD-13 · F-13-01…04, module #41) — route <c>api/main/Complaint</c>, 23 endpoint: đọc ×12 (Index · Detail · Compensate) · ghi ×11 (quyền theo tệp luồng §3 — DEV CHỐT 7:
/// Create (K51) · Edit (R67) · Start (K52, kèm Assign) · Resolve (K53) · Reopen (K54) · Compensate (K55, kèm gắn / gỡ gắn đền bù và hoàn tiền)). KHÔNG Xuất / Nhập Excel, KHÔNG Delete / hàng loạt (DEV CHỐT 5).
/// Mọi lệnh ghi mang <c>RequestId</c> (DC-08).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ComplaintController : BaseController<Complaint, IComplaintService>
{
    /// <summary>Khởi tạo controller với dịch vụ khiếu nại.</summary>
    /// <param name="service">Dịch vụ khiếu nại.</param>
    public ComplaintController(IComplaintService service) : base(service)
    {
    }

    // ── READ ──

    /// <summary>Danh sách khiếu nại (M15).</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="users">Nguồn quyền theo vai trò đang chọn (cùng nguồn với bộ lọc quyền).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang khiếu nại; cột «Nội dung» rỗng khi người gọi không giữ quyền <c>Detail</c> (R-13-04-17).</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ComplaintItemDTO>>> SearchPaged([FromQuery] ComplaintSearchPagedCommand model, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.SearchPagedAsync(model, PermissionFilter.Holds(HttpContext, users, "Complaint", "Detail"), ct);

    /// <summary>Hàng chip trạng thái.</summary>
    /// <param name="model">Bộ lọc (bỏ qua trạng thái).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EComplaintStatus>>>> Count([FromQuery] ComplaintSearchPagedCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Ba thẻ đếm.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba số.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Summary")]
    public async Task<APIResponse<ComplaintSummaryDTO>> Summary(CancellationToken ct)
        => await Service.Summary(ct);

    /// <summary>Chi tiết khiếu nại (M9) — quyền RIÊNG Detail.</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ComplaintDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Ô tìm đơn của hộp ghi / sửa (chỉ đọc).</summary>
    /// <param name="model">Chuỗi tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đơn khớp.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchReservations")]
    public async Task<APIResponse<ComplaintReservationSearchDTO>> SearchReservations([FromQuery] ComplaintReservationSearchCommand model, CancellationToken ct)
        => await Service.SearchReservations(model, ct);

    /// <summary>Danh sách của ô «Phòng / đơn» (chỉ đọc; <c>key</c> trống = đơn đang ở).</summary>
    /// <param name="key">Chuỗi gõ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Gợi ý đơn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("ReservationOptions")]
    public async Task<APIResponse<List<ComplaintReservationChoiceDTO>>> ReservationOptions([FromQuery] string? key, CancellationToken ct)
        => await Service.ReservationOptions(key, ct);

    /// <summary>Đơn đã chọn + phòng-đơn.</summary>
    /// <param name="id">Mã đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đơn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetReservation/{id}")]
    public async Task<APIResponse<ComplaintReservationDTO>> GetReservation(int id, CancellationToken ct)
        => await Service.GetReservation(id, ct);

    /// <summary>Loại khiếu nại cho ô chọn / ô lọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Loại khiếu nại.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CategoryOptions")]
    public async Task<APIResponse<List<ComplaintCategoryOptionDTO>>> CategoryOptions(CancellationToken ct)
        => await Service.CategoryOptions(ct);

    /// <summary>Người dùng của lõi cho ô chọn người phụ trách.</summary>
    /// <param name="key">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Người dùng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchAssignees")]
    public async Task<APIResponse<List<ComplaintUserOptionDTO>>> SearchAssignees([FromQuery] string? key, CancellationToken ct)
        => await Service.SearchAssignees(key, ct);

    /// <summary>Ngữ cảnh mở hộp ghi đền bù (M4).</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Compensate")]
    [HttpGet("GetCompensationContext/{id}")]
    public async Task<APIResponse<ComplaintCompensationContextDTO>> GetCompensationContext(int id, CancellationToken ct)
        => await Service.GetCompensationContext(id, ct);

    /// <summary>Giao dịch đền bù để gắn (M6).</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ứng viên.</returns>
    [AuthorizePermission("Compensate")]
    [HttpGet("CompensationCandidates/{id}")]
    public async Task<APIResponse<List<ComplaintTransactionDTO>>> CompensationCandidates(int id, CancellationToken ct)
        => await Service.CompensationCandidates(id, ct);

    /// <summary>Giao dịch hoàn tiền để gắn (M13).</summary>
    /// <param name="id">Mã khiếu nại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ứng viên.</returns>
    [AuthorizePermission("Compensate")]
    [HttpGet("RefundCandidates/{id}")]
    public async Task<APIResponse<List<ComplaintTransactionDTO>>> RefundCandidates(int id, CancellationToken ct)
        => await Service.RefundCandidates(id, ct);

    // ── WRITE ──

    /// <summary>K51 Ghi khiếu nại (action tên riêng + quyền Create — R67).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("CreateComplaint")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> CreateComplaint([FromBody] CreateComplaintCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa khiếu nại.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Edit")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> Edit([FromBody] EditComplaintCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Phân công (thao tác con của K52).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Start")]
    [HttpPost("Assign")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> Assign([FromBody] AssignComplaintCommand value, CancellationToken ct)
        => await Service.Assign(value, ct);

    /// <summary>K52 Bắt đầu xử lý.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Start")]
    [HttpPost("Start")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> Start([FromBody] ComplaintStateCommand value, CancellationToken ct)
        => await Service.Start(value, ct);

    /// <summary>K53 Đã xử lý xong.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Resolve")]
    [HttpPost("Resolve")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> Resolve([FromBody] ResolveComplaintCommand value, CancellationToken ct)
        => await Service.Resolve(value, ct);

    /// <summary>K54 Mở lại.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Reopen")]
    [HttpPost("Reopen")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> Reopen([FromBody] ReopenComplaintCommand value, CancellationToken ct)
        => await Service.Reopen(value, ct);

    /// <summary>K55 Ghi đền bù từ khiếu nại (qua Folio).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Compensate")]
    [HttpPost("Compensate")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> Compensate([FromBody] CompensateComplaintCommand value, CancellationToken ct)
        => await Service.Compensate(value, ct);

    /// <summary>Gắn đền bù đã ghi.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Compensate")]
    [HttpPost("LinkCompensation")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> LinkCompensation([FromBody] LinkComplaintTransactionCommand value, CancellationToken ct)
        => await Service.LinkCompensation(value, ct);

    /// <summary>Gỡ gắn đền bù.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Compensate")]
    [HttpPost("UnlinkCompensation")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> UnlinkCompensation([FromBody] UnlinkComplaintTransactionCommand value, CancellationToken ct)
        => await Service.UnlinkCompensation(value, ct);

    /// <summary>Gắn hoàn tiền.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Compensate")]
    [HttpPost("LinkRefund")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> LinkRefund([FromBody] LinkComplaintTransactionCommand value, CancellationToken ct)
        => await Service.LinkRefund(value, ct);

    /// <summary>Gỡ gắn hoàn tiền.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Compensate")]
    [HttpPost("UnlinkRefund")]
    public async Task<APIResponse<ComplaintSaveResultDTO>> UnlinkRefund([FromBody] UnlinkComplaintTransactionCommand value, CancellationToken ct)
        => await Service.UnlinkRefund(value, ct);
}

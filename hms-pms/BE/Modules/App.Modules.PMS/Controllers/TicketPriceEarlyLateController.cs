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
/// API phụ phí đến sớm và về muộn của khách sạn đang mở (F-04-03). Quyền theo tên action: <c>TicketPriceEarlyLate/Index · Edit · Delete</c> (A-09). Không Xuất / Nhập Excel, không API tra giá (dịch vụ nội bộ).
/// Mốc giờ lệch: xem <c>TicketPriceEarlyLateController.Item.cs</c>.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class TicketPriceEarlyLateController : BaseController<TicketPriceEALCheckIn, ITicketPriceEALCheckInService>
{
    private readonly ITicketPriceEALCheckInItemService _itemService;

    /// <summary>Hàm làm gì: khởi tạo controller với dịch vụ tiêu đề và dịch vụ mốc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ tiêu đề.</param>
    /// <param name="itemService">Dịch vụ mốc giờ.</param>
    public TicketPriceEarlyLateController(ITicketPriceEALCheckInService service, ITicketPriceEALCheckInItemService itemService) : base(service)
    {
        _itemService = itemService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách tiêu đề phân trang (R-04-03-25/26).</summary>
    /// <param name="model">Bộ lọc, phân trang, sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang tiêu đề.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<TicketPriceEALCheckInDTO>>> SearchPaged([FromQuery] TicketPriceEALCheckInSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Số đếm của hàng chip Hoạt động.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm theo chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] TicketPriceEALCheckInCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Chi tiết một tiêu đề kèm cảnh báo thiếu mốc.</summary>
    /// <param name="id">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<TicketPriceEALCheckInDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Ô lọc loại phòng.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchRoomTypes")]
    public async Task<APIResponse<List<TicketPriceEALRoomTypeOptionDTO>>> SearchRoomTypes([FromQuery] TicketPriceEALOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchRoomTypes(model, ct);

    /// <summary>Ô chọn loại phòng đang Sử dụng (hộp thêm).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchActiveRoomTypes")]
    public async Task<APIResponse<List<TicketPriceEALRoomTypeOptionDTO>>> SearchActiveRoomTypes([FromQuery] TicketPriceEALOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchActiveRoomTypes(model, ct);

    /// <summary>Ô lọc nhóm nguồn khách (nhãn «chưa có phụ phí»).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPartnerGroups")]
    public async Task<APIResponse<List<TicketPriceEALPartnerGroupOptionDTO>>> SearchPartnerGroups([FromQuery] TicketPriceEALOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchPartnerGroups(model, ct);

    /// <summary>Ô chọn nhóm nguồn khách đang Sử dụng (hộp thêm).</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchActivePartnerGroups")]
    public async Task<APIResponse<List<TicketPriceEALPartnerGroupOptionDTO>>> SearchActivePartnerGroups([FromQuery] TicketPriceEALOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchActivePartnerGroups(model, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm tiêu đề (luôn tắt).</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<TicketPriceEALCheckInDTO>> Create([FromBody] CreateTicketPriceEALCheckInCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa tên / bật tắt tiêu đề.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<TicketPriceEALCheckInDTO>> Edit([FromBody] EditTicketPriceEALCheckInCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá tiêu đề không còn mốc.</summary>
    /// <param name="id">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề vừa xoá.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<TicketPriceEALCheckInDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-04-03-45/46) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá hàng loạt.</summary>
    /// <param name="req">Lô đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Ngừng hoạt động hàng loạt.</summary>
    /// <param name="req">Lô đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);
}

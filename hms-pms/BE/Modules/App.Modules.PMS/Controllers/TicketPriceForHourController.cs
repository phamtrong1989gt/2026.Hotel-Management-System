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
/// API giá theo giờ (MOD-04 · F-04-02). Quyền theo <c>Controller/Action</c> (A-09): xem = Index; thêm / sửa / bật tắt = Edit; xoá = Delete. Không có tham số khách sạn: khách sạn lấy từ vai trò (A-83).
/// Phần mốc giờ ở <c>TicketPriceForHourController.Item.cs</c>, tham số giá giờ ở <c>.Setting.cs</c>.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class TicketPriceForHourController : BaseController<TicketPriceForHour, ITicketPriceForHourService>
{
    private readonly ITicketPriceForHourItemService _itemService;
    private readonly ITicketPriceHourSettingService _settingService;

    /// <summary>Hàm làm gì: khởi tạo controller với dịch vụ tiêu đề, mốc giờ và tham số.</summary>
    /// <param name="service">Dịch vụ tiêu đề.</param>
    /// <param name="itemService">Dịch vụ mốc giờ.</param>
    /// <param name="settingService">Dịch vụ tham số giá giờ.</param>
    public TicketPriceForHourController(ITicketPriceForHourService service, ITicketPriceForHourItemService itemService, ITicketPriceHourSettingService settingService) : base(service)
    {
        _itemService = itemService;
        _settingService = settingService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Danh sách tiêu đề (R-04-02-24/25).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<TicketPriceForHourDTO>>> SearchPaged([FromQuery] TicketPriceForHourSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Số đếm của hàng chip trạng thái.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] TicketPriceForHourCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Một tiêu đề kèm cảnh báo thiếu mốc (R-04-02-28).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<TicketPriceForHourDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Ô lọc loại phòng.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchRoomTypes")]
    public async Task<APIResponse<List<TicketPriceForHourRoomTypeOptionDTO>>> SearchRoomTypes([FromQuery] TicketPriceForHourOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchRoomTypes(model, ct);

    /// <summary>Ô chọn loại phòng đang Sử dụng.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchActiveRoomTypes")]
    public async Task<APIResponse<List<TicketPriceForHourRoomTypeOptionDTO>>> SearchActiveRoomTypes([FromQuery] TicketPriceForHourOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchActiveRoomTypes(model, ct);

    /// <summary>Ô lọc nhóm nguồn khách (R-04-02-29).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPartnerGroups")]
    public async Task<APIResponse<List<TicketPriceForHourPartnerGroupOptionDTO>>> SearchPartnerGroups([FromQuery] TicketPriceForHourOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchPartnerGroups(model, ct);

    /// <summary>Ô chọn nhóm nguồn khách đang Sử dụng.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchActivePartnerGroups")]
    public async Task<APIResponse<List<TicketPriceForHourPartnerGroupOptionDTO>>> SearchActivePartnerGroups([FromQuery] TicketPriceForHourOptionLookupCommand model, CancellationToken ct)
        => await Service.SearchActivePartnerGroups(model, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm tiêu đề (luôn tắt).</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<TicketPriceForHourDTO>> Create([FromBody] CreateTicketPriceForHourCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa Tên / công tắc Hoạt động.</summary>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<TicketPriceForHourDTO>> Edit([FromBody] EditTicketPriceForHourCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá tiêu đề không còn mốc.</summary>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<TicketPriceForHourDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-04-02-46/47) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá hàng loạt.</summary>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Ngừng hoạt động hàng loạt.</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);
}

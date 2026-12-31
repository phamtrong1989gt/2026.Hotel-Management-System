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
/// Đơn đặt phòng từ kênh bán (MOD-16 · F-16-06, F-16-07) — route <c>api/main/ChannelOrder</c>: xem (Index, Detail) · Kéo ngay (Pull) · Thử lại, Đã xử lý tay, Bỏ qua (Handle) ·
/// Áp dù hết phòng (Overbook). <c>HotelId</c> không có ở tham số nào — máy chủ suy từ vai trò (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ChannelOrderController : BaseController<ChannelOrder, IChannelOrderService>
{
    public ChannelOrderController(IChannelOrderService service) : base(service)
    {
    }

    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ChannelOrderDTO>>> SearchPaged([FromQuery] ChannelOrderSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EChannelOrderStatus>>>> Count([FromQuery] ChannelOrderCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    [AuthorizePermission("Index")]
    [HttpGet("GetStatus")]
    public async Task<APIResponse<ChannelOrderStatusDTO>> GetStatus(CancellationToken ct)
        => await Service.GetStatus(ct);

    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ChannelOrderDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    [AuthorizePermission("Pull")]
    [HttpPost("PullNow")]
    public async Task<APIResponse<ChannelOrderPullDTO>> PullNow(CancellationToken ct)
        => await Service.PullNow(ct);

    [AuthorizePermission("Handle")]
    [HttpPost("Retry")]
    public async Task<APIResponse<ChannelOrderActionDTO>> Retry([FromBody] ChannelOrderActionCommand value, CancellationToken ct)
        => await Service.Retry(value, ct);

    [AuthorizePermission("Handle")]
    [HttpPost("MarkHandled")]
    public async Task<APIResponse<bool>> MarkHandled([FromBody] ChannelOrderHandleCommand value, CancellationToken ct)
        => await Service.MarkHandled(value, ct);

    [AuthorizePermission("Handle")]
    [HttpPost("Ignore")]
    public async Task<APIResponse<bool>> Ignore([FromBody] ChannelOrderReasonCommand value, CancellationToken ct)
        => await Service.Ignore(value, ct);

    [AuthorizePermission("Overbook")]
    [HttpPost("ApplyOverbook")]
    public async Task<APIResponse<ChannelOrderActionDTO>> ApplyOverbook([FromBody] ChannelOrderReasonCommand value, CancellationToken ct)
        => await Service.ApplyOverbook(value, ct);
}

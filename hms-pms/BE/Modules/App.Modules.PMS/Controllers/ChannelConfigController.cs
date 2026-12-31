using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Cấu hình kết nối Hotel Link của khách sạn đang mở (MOD-16 · F-16-01, F-16-02) — route <c>api/main/ChannelConfig</c>: xem (Index) · công tắc, bốn nút Lưu, kiểm tra kết nối, lấy loại phòng (Edit).
/// KHÔNG danh sách, xoá, hàng loạt, Excel. <c>HotelId</c> không có ở tham số nào — máy chủ suy từ vai trò (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ChannelConfigController : BaseController<ChannelConnection, IChannelConfigService>
{
    public ChannelConfigController(IChannelConfigService service) : base(service)
    {
    }

    [AuthorizePermission("Index")]
    [HttpGet("Get")]
    public async Task<APIResponse<ChannelConnectionDTO>> Get(CancellationToken ct)
        => await Service.GetAsync($"{Request.Scheme}://{Request.Host}{Request.PathBase}", ct);

    [AuthorizePermission("Edit")]
    [HttpPost("SetActive")]
    public async Task<APIResponse<bool>> SetActive([FromBody] SetChannelActiveCommand value, CancellationToken ct)
        => await Service.SetActive(value, ct);

    [AuthorizePermission("Edit")]
    [HttpPost("SaveConnection")]
    public async Task<APIResponse<bool>> SaveConnection([FromBody] SaveChannelConnectionCommand value, CancellationToken ct)
        => await Service.SaveConnection(value, ct);

    [AuthorizePermission("Edit")]
    [HttpPost("SaveRoomMap")]
    public async Task<APIResponse<bool>> SaveRoomMap([FromBody] SaveChannelRoomMapCommand value, CancellationToken ct)
        => await Service.SaveRoomMap(value, ct);

    [AuthorizePermission("Edit")]
    [HttpPost("SaveDefaults")]
    public async Task<APIResponse<bool>> SaveDefaults([FromBody] SaveChannelDefaultsCommand value, CancellationToken ct)
        => await Service.SaveDefaults(value, ct);

    [AuthorizePermission("Edit")]
    [HttpPost("SaveSchedule")]
    public async Task<APIResponse<bool>> SaveSchedule([FromBody] SaveChannelScheduleCommand value, CancellationToken ct)
        => await Service.SaveSchedule(value, ct);

    [AuthorizePermission("Edit")]
    [HttpPost("TestConnection")]
    public async Task<APIResponse<bool>> TestConnection(CancellationToken ct)
        => await Service.TestConnection(ct);

    [AuthorizePermission("Edit")]
    [HttpPost("FetchRoomTypes")]
    public async Task<APIResponse<List<ChannelRoomOptionDTO>>> FetchRoomTypes(CancellationToken ct)
        => await Service.FetchRoomTypes(ct);
}

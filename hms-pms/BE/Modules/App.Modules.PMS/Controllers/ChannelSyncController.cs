using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Đồng bộ phòng trống và Nhật ký Hotel Link (MOD-16 · F-16-05, F-16-08) — route <c>api/main/ChannelSync</c>: xem, đọc từ Hotel Link, danh sách nhật ký (Index) · dữ liệu gửi nhận (Detail) · đẩy (Push).
/// <c>HotelId</c> không có ở tham số nào — máy chủ suy từ vai trò (A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ChannelSyncController : BaseController<ChannelChange, IChannelSyncService>
{
    public ChannelSyncController(IChannelSyncService service) : base(service)
    {
    }

    [AuthorizePermission("Index")]
    [HttpPost("Board")]
    public async Task<APIResponse<ChannelSyncBoardDTO>> Board([FromBody] ChannelSyncRangeCommand value, CancellationToken ct)
        => await Service.Board(value, ct);

    [AuthorizePermission("Index")]
    [HttpPost("ReadChannel")]
    public async Task<APIResponse<ChannelSyncReadDTO>> ReadChannel([FromBody] ChannelSyncRangeCommand value, CancellationToken ct)
        => await Service.ReadChannel(value, ct);

    [AuthorizePermission("Index")]
    [HttpPost("Holds")]
    public async Task<APIResponse<ChannelSyncHoldsDTO>> Holds([FromBody] ChannelSyncHoldsCommand value, CancellationToken ct)
        => await Service.Holds(value, ct);

    [AuthorizePermission("Push")]
    [HttpPost("Push")]
    public async Task<APIResponse<ChannelSyncPushDTO>> Push([FromBody] ChannelSyncPushCommand value, CancellationToken ct)
        => await Service.Push(value, ct);

    [AuthorizePermission("Index")]
    [HttpPost("SearchLogs")]
    public async Task<APIResponse<List<ChannelSyncLogDTO>>> SearchLogs([FromBody] ChannelSyncLogSearchPagedCommand value, CancellationToken ct)
        => await Service.SearchLogs(value, ct);

    [AuthorizePermission("Index")]
    [HttpGet("LogUsers")]
    public async Task<APIResponse<List<ChannelSyncLogUserDTO>>> LogUsers(CancellationToken ct)
        => await Service.LogUsers(ct);

    [AuthorizePermission("Detail")]
    [HttpGet("GetLog/{id}")]
    public async Task<APIResponse<ChannelSyncLogDetailDTO>> GetLog(int id, CancellationToken ct)
        => await Service.GetLog(id, ct);
}

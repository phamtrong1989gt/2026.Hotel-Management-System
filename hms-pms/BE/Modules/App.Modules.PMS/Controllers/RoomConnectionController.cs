using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API phòng thông nhau (MOD-02 · F-02-07; Quản lý khách sạn) — route <c>api/main/RoomConnection</c>; KHÔNG route / menu FE riêng: khối nằm TRONG hộp Sửa phòng (A-90 mục 1). 4 endpoint. Quyền: <c>Index</c> (xem + ô chọn phòng) · <c>Edit</c> (thêm) · <c>Delete</c> (gỡ).
/// Controller chỉ gọi dịch vụ — không chứa nghiệp vụ.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class RoomConnectionController : BaseController<RoomConnection, IRoomConnectionService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ phòng thông nhau. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ phòng thông nhau.</param>
    public RoomConnectionController(IRoomConnectionService service) : base(service)
    {
    }

    /// <summary>Các phòng thông nhau của một phòng (cả hai chiều của cặp).</summary>
    /// <param name="model">Phòng đang mở.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách phòng thông nhau.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetByRoom")]
    public async Task<APIResponse<List<RoomConnectionDTO>>> GetByRoom([FromQuery] RoomConnectionListCommand model, CancellationToken ct)
        => await Service.GetByRoom(model, ct);

    /// <summary>Ô chọn phòng của hộp «Thêm phòng thông nhau» (phân trang + tìm theo mã).</summary>
    /// <param name="model">Phòng đang mở + từ khoá + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng được phép chọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchRooms")]
    public async Task<APIResponse<List<RoomConnectionRoomOptionDTO>>> SearchRooms([FromQuery] RoomConnectionLookupCommand model, CancellationToken ct)
        => await Service.SearchRooms(model, ct);

    /// <summary>Thêm một cặp phòng thông nhau.</summary>
    /// <param name="value">Hai phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa thêm.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<RoomConnectionDTO>> Create([FromBody] CreateRoomConnectionCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Gỡ một cặp phòng thông nhau.</summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="otherRoomId">Phòng kia của cặp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gỡ.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{roomId}/{otherRoomId}")]
    public async Task<APIResponse<RoomConnectionDTO>> Delete(int roomId, int otherRoomId, CancellationToken ct)
        => await Service.Delete(roomId, otherRoomId, ct);
}

using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API ghi chú nâng cao gắn phòng (MOD-02 · F-02-08; Quản lý khách sạn) — route <c>api/main/RoomAdvancedNote</c>; KHÔNG route / menu FE riêng: khối nằm TRONG hộp Sửa phòng (A-90 mục 1). 4 endpoint. Quyền: <c>Index</c> (xem + ô chọn nhãn) · <c>Edit</c> (gắn) · <c>Delete</c> (gỡ).
/// Controller chỉ gọi dịch vụ — không chứa nghiệp vụ.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class RoomAdvancedNoteController : BaseController<RoomAdvancedNote, IRoomAdvancedNoteService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ ghi chú gắn phòng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ ghi chú nâng cao gắn phòng.</param>
    public RoomAdvancedNoteController(IRoomAdvancedNoteService service) : base(service)
    {
    }

    /// <summary>Các nhãn đã gắn cho một phòng.</summary>
    /// <param name="model">Phòng đang mở.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách nhãn đã gắn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetByRoom")]
    public async Task<APIResponse<List<RoomAdvancedNoteDTO>>> GetByRoom([FromQuery] RoomAdvancedNoteListCommand model, CancellationToken ct)
        => await Service.GetByRoom(model, ct);

    /// <summary>Ô chọn nhãn của hộp «Gắn ghi chú» (đang Sử dụng, chưa gắn).</summary>
    /// <param name="model">Phòng đang mở + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Nhãn được phép chọn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchNotes")]
    public async Task<APIResponse<List<RoomAdvancedNoteOptionDTO>>> SearchNotes([FromQuery] RoomAdvancedNoteLookupCommand model, CancellationToken ct)
        => await Service.SearchNotes(model, ct);

    /// <summary>Gắn một nhãn cho phòng.</summary>
    /// <param name="value">Phòng + nhãn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gắn.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<RoomAdvancedNoteDTO>> Create([FromBody] CreateRoomAdvancedNoteCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Gỡ một nhãn khỏi phòng.</summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="advancedNoteId">Nhãn cần gỡ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gỡ.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{roomId}/{advancedNoteId}")]
    public async Task<APIResponse<RoomAdvancedNoteDTO>> Delete(int roomId, int advancedNoteId, CancellationToken ct)
        => await Service.Delete(roomId, advancedNoteId, ct);
}

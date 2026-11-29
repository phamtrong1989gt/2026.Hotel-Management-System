using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ ghi chú nâng cao gắn phòng (<see cref="RoomAdvancedNote"/>; module <c>RoomAdvancedNote</c>, MOD-02 · F-02-08; Quản lý khách sạn) — xem theo phòng · ô chọn nhãn · gắn · gỡ. KHÔNG sửa (R-02-08-8). Gắn nhiều phòng một lần là việc của
/// <c>RoomController.BatchAssignNote</c> (R-02-08-10). Bảng nối KHÔNG có <c>Id</c> / <c>HotelId</c>; phạm vi khách sạn thừa hưởng từ <c>Room</c> (R-02-08-7); nhãn là danh mục THEO KHÁCH SẠN, phải cùng khách sạn với phòng — A-97 (chỉ đọc).
/// </summary>
public interface IRoomAdvancedNoteService : IService<RoomAdvancedNote>
{
    /// <summary>Các nhãn đã gắn cho MỘT phòng (kể cả nhãn đã Ngừng sử dụng).</summary>
    /// <param name="command">Phòng đang mở.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách nhãn đã gắn.</returns>
    Task<APIResponse<List<RoomAdvancedNoteDTO>>> GetByRoom(RoomAdvancedNoteListCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn nhãn: đang Sử dụng và chưa gắn cho phòng.</summary>
    /// <param name="command">Phòng đang mở + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách nhãn được phép chọn.</returns>
    Task<APIResponse<List<RoomAdvancedNoteOptionDTO>>> SearchNotes(RoomAdvancedNoteLookupCommand command, CancellationToken ct = default);

    /// <summary>Gắn MỘT nhãn cho phòng.</summary>
    /// <param name="model">Phòng + nhãn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gắn hoặc lỗi.</returns>
    Task<APIResponse<RoomAdvancedNoteDTO>> Create(CreateRoomAdvancedNoteCommand model, CancellationToken ct = default);

    /// <summary>Gỡ MỘT nhãn khỏi phòng (xoá thật dòng nối; bản ghi nhãn ở MOD-01 còn nguyên).</summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="advancedNoteId">Nhãn cần gỡ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gỡ hoặc «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<RoomAdvancedNoteDTO>> Delete(int roomId, int advancedNoteId, CancellationToken ct = default);
}

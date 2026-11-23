using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ phòng thông nhau (<see cref="RoomConnection"/>; module <c>RoomConnection</c>, MOD-02 · F-02-07; Quản lý khách sạn) — đúng các hàm mà <c>api.yaml</c> khai: xem theo phòng · ô chọn phòng · thêm · gỡ. KHÔNG sửa (R-02-07-8): cặp chỉ thêm và xoá.
/// Bảng nối KHÔNG có <c>Id</c> / <c>HotelId</c> nên dịch vụ KHÔNG dùng <c>ICrudServiceSplit</c>; phạm vi khách sạn thừa hưởng từ <c>Room</c> (R-02-07-4).
/// </summary>
public interface IRoomConnectionService : IService<RoomConnection>
{
    /// <summary>Các phòng thông nhau của MỘT phòng (cả hai chiều của cặp).</summary>
    /// <param name="command">Phòng đang mở.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách phòng kia kèm mã / khu vực / tầng / loại phòng.</returns>
    Task<APIResponse<List<RoomConnectionDTO>>> GetByRoom(RoomConnectionListCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn phòng của hộp «Thêm phòng thông nhau» (phân trang + tìm theo mã ở máy chủ).</summary>
    /// <param name="command">Phòng đang mở + từ khoá + trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng được phép chọn.</returns>
    Task<APIResponse<List<RoomConnectionRoomOptionDTO>>> SearchRooms(RoomConnectionLookupCommand command, CancellationToken ct = default);

    /// <summary>Thêm MỘT cặp phòng thông nhau (ghi theo thứ tự <c>RoomId</c> nhỏ trước).</summary>
    /// <param name="model">Hai phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa thêm hoặc lỗi.</returns>
    Task<APIResponse<RoomConnectionDTO>> Create(CreateRoomConnectionCommand model, CancellationToken ct = default);

    /// <summary>Gỡ MỘT cặp (xoá thật dòng nối; đơn đã xếp phòng không đổi).</summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="otherRoomId">Phòng kia của cặp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gỡ hoặc «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<RoomConnectionDTO>> Delete(int roomId, int otherRoomId, CancellationToken ct = default);
}

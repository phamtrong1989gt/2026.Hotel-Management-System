using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="RoomMoveHistory"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-06, ở module Loại phòng CHỈ ĐỌC để đếm <c>FromRoomTypeId</c> + <c>ToRoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// module Đặt phòng dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request); thêm MỘT hàm đếm theo HÀNG cho cả hai cột loại phòng.
/// </summary>
public interface IRoomMoveHistoryRepository : IEntityBaseRepository<RoomMoveHistory>, IRoutedRepository<IRoomMoveHistoryRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng lịch sử đổi phòng theo từng loại phòng, tính theo HÀNG — một dòng có <c>FromRoomTypeId</c> HOẶC <c>ToRoomTypeId</c> bằng Id loại phòng thì tính MỘT cho loại phòng đó (dòng có cả hai bằng nhau không bị đếm hai lần);
    /// CHỈ trong khách sạn của request (repository có phạm vi). Tham số: <paramref name="roomTypeIds"/> — các Id loại phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomTypeId → số dòng» chỉ gồm loại phòng CÓ dòng (hàng NULL ở cột nào thì không tính ở cột đó). Tác dụng phụ: hai lần đọc CSDL (mỗi cột một GROUP BY), không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomTypeIds">Các Id loại phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng lịch sử theo từng Id loại phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm dòng lịch sử đổi phòng theo từng phòng, tính theo HÀNG — một dòng có <c>FromRoomId</c> HOẶC <c>ToRoomId</c> bằng Id phòng thì tính MỘT cho phòng đó (dòng có cả hai bằng nhau không bị đếm hai lần; R-02-05-14, DC-12), CHỈ trong khách sạn của request.
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng. Tác dụng phụ: hai lần đọc CSDL (mỗi cột một GROUP BY), không ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng lịch sử theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);
}

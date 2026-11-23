using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="ReservationRoom"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-06, ở module Loại phòng CHỈ ĐỌC để đếm <c>ReservationRoom.RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// module Đặt phòng dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request); thêm MỘT hàm đếm gom nhóm theo loại phòng cho đếm tham chiếu một dòng và theo lô.
/// </summary>
public interface IReservationRoomRepository : IEntityBaseRepository<ReservationRoom>, IRoutedRepository<IReservationRoomRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm phòng-đơn (mọi trạng thái, kể cả lịch sử) theo từng loại phòng bằng MỘT câu GROUP BY trên <c>RoomTypeId</c> (nền của đếm tham chiếu — R-02-04-13/20, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="roomTypeIds"/> — các Id loại phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomTypeId → số phòng-đơn» chỉ gồm loại phòng CÓ phòng-đơn. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomTypeIds">Các Id loại phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phòng-đơn theo từng Id loại phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm phòng-đơn theo từng phòng bằng MỘT câu GROUP BY trên <c>RoomId</c> (nền của đếm tham chiếu DC-12 của module Phòng — R-02-05-14), CHỈ trong phạm vi của repository (có phạm vi khách sạn khi entity theo khách sạn).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng (hàng <c>RoomId</c> NULL bị loại). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);
}

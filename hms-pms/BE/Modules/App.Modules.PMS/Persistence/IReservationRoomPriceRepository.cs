using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="ReservationRoomPrice"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-06, ở module Phòng (#11) CHỈ ĐỌC để đếm <c>RoomId</c> (R-02-05-14, DC-12; luật B1–B2).
/// Không có dịch vụ / controller đi kèm ở đây; module sở hữu dùng NGUYÊN repository này (không ghi đè phần đã có).
/// </summary>
public interface IReservationRoomPriceRepository : IEntityBaseRepository<ReservationRoomPrice>, IRoutedRepository<IReservationRoomPriceRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng ReservationRoomPrice theo từng phòng bằng MỘT câu GROUP BY trên <c>RoomId</c> (nền của đếm tham chiếu DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);
}

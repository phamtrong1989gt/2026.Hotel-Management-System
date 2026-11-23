using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="NightAuditAvailability"/> (KHÔNG theo khách sạn — bảng không có <c>HotelId</c>, nên repository thường) — bảng của MOD-11, ở module Loại phòng CHỈ ĐỌC để đếm <c>NightAuditAvailability.RoomTypeId</c> (R-02-04-13/20, DC-12; luật B1–B2).
/// Không có dịch vụ / controller đi kèm ở đây; module Đóng ngày dùng NGUYÊN repository này (không ghi đè). Khoá chính TỔ HỢP (không có <c>Id</c>) nên các hàm theo <c>Id</c> của <see cref="IEntityBaseRepository{T}"/> KHÔNG dùng được cho bảng này; thêm MỘT hàm đếm gom nhóm theo loại phòng.
/// </summary>
public interface INightAuditAvailabilityRepository : IEntityBaseRepository<NightAuditAvailability>, IRoutedRepository<INightAuditAvailabilityRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng số phòng khả dụng chốt lúc Đóng ngày theo từng loại phòng bằng MỘT câu GROUP BY trên <c>RoomTypeId</c> (nền của đếm tham chiếu — R-02-04-13/20, DC-12). Bảng không có <c>HotelId</c> nên đếm TRẦN theo <c>RoomTypeId</c> (<c>RoomType.Id</c> duy nhất toàn hệ thống), KHÔNG lọc khách sạn.
    /// ⚠ CHỈ nhận <c>RoomTypeId</c> ĐÃ nạp qua repository CÓ PHẠM VI (<c>ExistsAsync</c> / <c>GetByIdsAsync</c> / entity đã tải của khách sạn đang làm việc): đưa vào Id chưa kiểm phạm vi sẽ lộ số dòng của khách sạn khác — hàm này tự nó KHÔNG chặn.
    /// Tham số: <paramref name="roomTypeIds"/> — các Id loại phòng (đã kiểm phạm vi) cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomTypeId → số dòng» chỉ gồm loại phòng CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomTypeIds">Các Id loại phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id loại phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default);
}

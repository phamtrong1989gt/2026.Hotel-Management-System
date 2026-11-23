using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Room"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của F-02-05, ở module Khu vực CHỈ ĐỌC để đếm <c>Room.ZoneId</c> (R-02-02-10/11/13/14, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// module Loại phòng (#10) và module Phòng (#11) dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request; <c>CountAsync</c> cho đếm một loại phòng);
/// thêm MỘT hàm đếm gom nhóm theo khu vực cho đếm tham chiếu theo lô (M6 / BatchDelete / BatchDeactivate).
/// </summary>
public interface IRoomRepository : IEntityBaseRepository<Room>, IRoutedRepository<IRoomRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm phòng theo từng khu vực bằng MỘT câu GROUP BY (nền của đếm tham chiếu một dòng và theo lô — R-02-02-10/11/13/14, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="zoneIds"/> — các Id khu vực cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ZoneId → (tổng, đang Sử dụng)» chỉ gồm khu vực CÓ phòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="zoneIds">Các Id khu vực cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phòng theo từng Id khu vực có tham chiếu.</returns>
    Task<Dictionary<int, ZoneChildCount>> CountByZoneAsync(IReadOnlyCollection<int> zoneIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm phòng theo từng loại phòng bằng MỘT câu GROUP BY trên <c>RoomTypeId</c> (nền của đếm tham chiếu một dòng và theo lô của module Loại phòng #10 — R-02-04-11/13/20, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="roomTypeIds"/> — các Id loại phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomTypeId → (tổng, đang Sử dụng)» chỉ gồm loại phòng CÓ phòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomTypeIds">Các Id loại phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phòng theo từng Id loại phòng có tham chiếu.</returns>
    Task<Dictionary<int, RoomTypeRoomCount>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm phòng theo từng tầng bằng MỘT câu GROUP BY trên <c>FloorId</c> (nền của đếm tham chiếu một dòng và theo lô của module Tầng #9 — R-02-03-12/13/14, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="floorIds"/> — các Id tầng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «FloorId → (tổng, đang Sử dụng)» chỉ gồm tầng CÓ phòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="floorIds">Các Id tầng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phòng theo từng Id tầng có tham chiếu.</returns>
    Task<Dictionary<int, FloorRoomCount>> CountByFloorAsync(IReadOnlyCollection<int> floorIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm phòng theo Trạng thái (true / false) với bộ lọc hiện tại của danh sách — nền của hàng chip trạng thái (R-02-05-19), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc (đã BỎ lọc Trạng thái); <paramref name="ct"/> — token huỷ. Trả về: từ điển «Status → số phòng». Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phòng theo từng Trạng thái.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Room, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: <c>Order</c> lớn nhất của các phòng CÙNG TẦNG (mọi trạng thái) — nền của «Thứ tự điền sẵn» và Order tự tăng của tạo theo dải / nhập file (R-02-05-8, R-02-05-23), CHỈ trong khách sạn của request.
    /// Tham số: <paramref name="floorId"/> — Id tầng; <paramref name="ct"/> — token huỷ. Trả về: giá trị lớn nhất, hoặc <c>null</c> khi tầng chưa có phòng. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="floorId">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>Order</c> lớn nhất của tầng; <c>null</c> khi chưa có phòng.</returns>
    Task<int?> GetMaxOrderByFloorAsync(int floorId, CancellationToken ct = default);
}

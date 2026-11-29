using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Floor"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của F-02-03, ở module Khu vực CHỈ ĐỌC để đếm <c>Floor.ZoneId</c> (R-02-02-11/13/14, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// module Tầng dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request); thêm MỘT hàm đếm gom nhóm cho đếm tham chiếu theo lô (M6 / BatchDelete / BatchDeactivate).
/// </summary>
public interface IFloorRepository : IEntityBaseRepository<Floor>, IRoutedRepository<IFloorRepository>, ICrossHotelWriteRepository<Floor>
{
    /// <summary>
    /// Hàm làm gì: đếm tầng theo từng khu vực bằng MỘT câu GROUP BY (nền của đếm tham chiếu một dòng và theo lô — R-02-02-11/13/14, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="zoneIds"/> — các Id khu vực cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ZoneId → (tổng, đang Sử dụng)» chỉ gồm khu vực CÓ tầng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="zoneIds">Các Id khu vực cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tầng theo từng Id khu vực có tham chiếu.</returns>
    Task<Dictionary<int, ZoneChildCount>> CountByZoneAsync(IReadOnlyCollection<int> zoneIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì (module Tầng #9 THÊM — không đổi thành viên cũ): đếm số tầng CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="Floor.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Khu vực / Mã / Tên; KHÔNG chứa cột chip); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Floor, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì (module Tầng #9 THÊM): lấy <see cref="Floor.Order"/> LỚN NHẤT trong số MỌI tầng của MỘT khu vực (kể cả Ngừng sử dụng) bằng MỘT câu MAX — nền của <c>GetNextOrder</c> (R-02-03-9).
    /// Tham số: <paramref name="zoneId"/> — khu vực (đã được dịch vụ kiểm cùng khách sạn); <paramref name="ct"/> — token huỷ. Trả về: giá trị lớn nhất, hoặc <c>null</c> khi khu vực chưa có tầng.
    /// Tác dụng phụ: một lần đọc CSDL, không ghi; chỉ trong khách sạn của request (repository có phạm vi); ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="zoneId">Id khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự lớn nhất hoặc <c>null</c> khi chưa có tầng.</returns>
    Task<int?> GetMaxOrderByZoneAsync(int zoneId, CancellationToken ct = default);
}

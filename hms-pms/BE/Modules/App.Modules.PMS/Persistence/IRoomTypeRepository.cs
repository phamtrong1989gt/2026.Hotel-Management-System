using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="RoomType"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>: mọi hàm đọc / ghi chuẩn của <see cref="IEntityBaseRepository{T}"/> tự lọc theo khách sạn của request, hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403 — H1, A-84).
/// Riêng việc gom đếm theo trạng thái cho hàng chip (Rule 16) và tra Thứ tự lớn nhất để điền sẵn ô Thứ tự (R-02-04-9) cần truy vấn nên khai thêm <see cref="CountByStatusAsync"/> và <see cref="GetMaxOrderAsync"/>. Lọc Mã / Tên / Sức chứa / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IRoomTypeRepository : IEntityBaseRepository<RoomType>, IRoutedRepository<IRoomTypeRepository>, ICrossHotelWriteRepository<RoomType>
{
    /// <summary>
    /// Hàm làm gì: đếm số loại phòng CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="RoomType.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên / Sức chứa; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<RoomType, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: lấy <see cref="RoomType.Order"/> LỚN NHẤT trong số MỌI loại phòng của khách sạn đang làm việc (kể cả Ngừng sử dụng) bằng MỘT câu MAX — nền của <c>GetNextOrder</c> (R-02-04-9).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: giá trị lớn nhất, hoặc <c>null</c> khi khách sạn chưa có loại phòng nào. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự lớn nhất hoặc <c>null</c> khi chưa có bản ghi.</returns>
    Task<int?> GetMaxOrderAsync(CancellationToken ct = default);
}

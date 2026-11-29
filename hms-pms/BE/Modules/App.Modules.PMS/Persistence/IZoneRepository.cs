using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Zone"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>: mọi hàm đọc / ghi chuẩn của <see cref="IEntityBaseRepository{T}"/> tự lọc theo khách sạn của request, hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403 — H1, A-84).
/// Riêng việc gom đếm theo trạng thái cho hàng chip (Rule 16) cần truy vấn nên khai thêm <see cref="CountByStatusAsync"/>. Lọc Mã / Tên / Loại / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IZoneRepository : IEntityBaseRepository<Zone>, IRoutedRepository<IZoneRepository>, ICrossHotelWriteRepository<Zone>
{
    /// <summary>
    /// Hàm làm gì: đếm số khu vực CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="Zone.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên / Loại; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Zone, bool>> predicate, CancellationToken ct = default);
}

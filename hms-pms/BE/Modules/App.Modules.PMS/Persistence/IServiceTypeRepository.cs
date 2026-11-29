using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="ServiceType"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN nên cài đặt kế thừa <c>HotelScopedRepository</c> — H1, A-84). Hàm đọc / ghi chuẩn (tìm phân trang, đếm, thêm, sửa, xoá) lấy từ <see cref="IEntityBaseRepository{T}"/>
/// và đều tự lọc / từ chối theo khách sạn của request; riêng việc gom đếm theo trạng thái cho hàng chip (Rule 16) cần truy vấn nên khai thêm <see cref="CountByStatusAsync"/>. Lọc Mã / Tên / Bản chất / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IServiceTypeRepository : IEntityBaseRepository<ServiceType>, IRoutedRepository<IServiceTypeRepository>, ICrossHotelWriteRepository<ServiceType>
{
    /// <summary>
    /// Hàm làm gì: đếm số loại dịch vụ theo cờ <see cref="ServiceType.Status"/> bằng MỘT câu GROUP BY ở CSDL, CHỈ trong khách sạn đang chọn (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên / Bản chất; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng của khách sạn đang chọn.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<ServiceType, bool>> predicate, CancellationToken ct = default);
}

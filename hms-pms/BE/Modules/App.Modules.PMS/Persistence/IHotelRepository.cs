using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Hotel"/> (ca B — Operational, gắn route). Hotel KHÔNG có <c>HotelId</c> nên repository KHÔNG kế thừa <c>HotelScopedRepository</c> (R-02-01-48): đọc / ghi MỌI khách sạn. Hàm đọc / ghi chuẩn lấy từ <see cref="IEntityBaseRepository{T}"/>;
/// khai thêm <see cref="CountByStatusAsync"/> (hàng chip trạng thái — Rule 16). Lọc Mã / Tên / MST / Điện thoại / Email / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IHotelRepository : IEntityBaseRepository<Hotel>, IRoutedRepository<IHotelRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm số khách sạn theo cờ <see cref="Hotel.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái — M1). Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (KHÔNG chứa cột chip);
    /// <paramref name="ct"/> — token huỷ. Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Hotel, bool>> predicate, CancellationToken ct = default);
}

using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="GuestClass"/> (ca B — Operational, gắn route). Hàm đọc / ghi chuẩn (tìm phân trang, đếm, thêm, sửa, xoá) lấy từ <see cref="IEntityBaseRepository{T}"/>;
/// riêng việc gom đếm theo trạng thái cho hàng chip (Rule 16) cần truy vấn nên khai thêm <see cref="CountByStatusAsync"/>. Lọc Mã / Tên / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IGuestClassRepository : IEntityBaseRepository<GuestClass>, IRoutedRepository<IGuestClassRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm số hạng khách theo cờ <see cref="GuestClass.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application;
    /// <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<GuestClass, bool>> predicate, CancellationToken ct = default);
}

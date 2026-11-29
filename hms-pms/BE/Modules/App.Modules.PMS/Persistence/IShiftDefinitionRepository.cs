using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="ShiftDefinition"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>: mọi hàm đọc / ghi chuẩn của <see cref="IEntityBaseRepository{T}"/> chỉ thấy khách sạn của request, Id khách sạn khác ⇒ 403).
/// Thêm hai truy vấn: gom đếm theo trạng thái cho hàng chip (Rule 16) và <c>Order</c> lớn nhất để điền sẵn Thứ tự (R-10-09-9). Lọc Tên / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IShiftDefinitionRepository : IEntityBaseRepository<ShiftDefinition>, IRoutedRepository<IShiftDefinitionRepository>, ICrossHotelWriteRepository<ShiftDefinition>
{
    /// <summary>
    /// Hàm làm gì: đếm số ca CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="ShiftDefinition.IsActive"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Tên; KHÔNG chứa cột chip); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «IsActive → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Đang dùng / Ngừng dùng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<ShiftDefinition, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: <c>Order</c> lớn nhất của MỌI ca cùng khách sạn (kể cả Ngừng dùng) để điền sẵn Thứ tự = lớn nhất + 1 (R-10-09-9).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: giá trị lớn nhất hoặc <c>null</c> khi khách sạn chưa có ca nào. Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Order lớn nhất hoặc null.</returns>
    Task<int?> GetMaxOrderAsync(CancellationToken ct = default);
}

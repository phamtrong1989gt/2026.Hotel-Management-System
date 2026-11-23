using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Warehouse"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>). Khai thêm <see cref="ICrossHotelWriteRepository{T}"/>:
/// K77 tạo Kho chính <c>KHO_CHINH</c> cho khách sạn MỚI bằng <c>AddForNewHotelAsync</c> (H1b, R-02-01-32). Người gọi DUY NHẤT của đường ghi hẹp này là <c>Application/HotelService.cs</c> (gate <c>HotelScopeArchitectureTests</c>).
/// Module Warehouse (#14) dùng NGUYÊN repository này (không ghi đè phần đã có) cho các hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> và chỉ THÊM MỘT hàm đọc gom nhóm cho hàng chip trạng thái (Rule 16): <see cref="CountByIsActiveAsync"/>.
/// </summary>
public interface IWarehouseRepository :
    IEntityBaseRepository<Warehouse>,
    IRoutedRepository<IWarehouseRepository>,
    ICrossHotelWriteRepository<Warehouse>
{
    /// <summary>
    /// Hàm làm gì: đếm kho theo cờ <c>IsActive</c> (Sử dụng / Ngừng sử dụng) bằng MỘT câu GROUP BY — nền của hàng chip trạng thái «Tất cả · Sử dụng · Ngừng sử dụng» (Rule 16, R-02-16-10), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «IsActive → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByIsActiveAsync(Expression<Func<Warehouse, bool>> predicate, CancellationToken ct = default);
}

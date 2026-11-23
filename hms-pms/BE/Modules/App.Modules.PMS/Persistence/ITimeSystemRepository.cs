using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TimeSystem"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-11; ở module Dịch vụ CHỈ ĐỌC ngày hệ thống để gắn nhãn «Chưa hiệu lực» / «Hết hiệu lực» (R-02-10-33).
/// Module MOD-11 dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request.
/// </summary>
public interface ITimeSystemRepository : IEntityBaseRepository<TimeSystem>, IRoutedRepository<ITimeSystemRepository>
{
    /// <summary>
    /// Hàm làm gì: lấy ngày hệ thống (giờ 00:00:00) của khách sạn đang làm việc — đúng MỘT dòng mỗi khách sạn (<c>UX_TimeSystem_HotelId</c>).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: ngày hệ thống, hoặc <c>null</c> khi khách sạn chưa có dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống của khách sạn hoặc null.</returns>
    Task<DateTime?> GetBusinessDateAsync(CancellationToken ct = default);
}

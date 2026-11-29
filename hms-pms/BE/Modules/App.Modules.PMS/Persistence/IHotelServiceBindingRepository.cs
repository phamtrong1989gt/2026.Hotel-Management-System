using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="HotelServiceBinding"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của module HotelServiceBinding; module Dịch vụ dùng NGUYÊN repository này để chặn Ngừng sử dụng / xoá / đổi BillType / đổi IsNET khi dịch vụ đang gán (R-02-10-18/20/36).
/// Khoá chính TỔ HỢP (không <c>Id</c>) ⇒ KHÔNG dùng hàm theo Id (<c>GetByIdAsync</c> / <c>GetByIdsAsync</c> / <c>ExistsAsync(id)</c>); đọc bằng điều kiện. Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request.
/// </summary>
public interface IHotelServiceBindingRepository : IEntityBaseRepository<HotelServiceBinding>, IRoutedRepository<IHotelServiceBindingRepository>, ICrossHotelWriteRepository<HotelServiceBinding>
{
    /// <summary>
    /// Hàm làm gì: lấy các dòng gán của một tập dịch vụ bằng MỘT truy vấn, CHỈ trong khách sạn của request (repository có phạm vi) — nền của chặn Ngừng sử dụng / xoá và của cột «Đang gán cho cấu hình» (R-02-10-36).
    /// Tham số: <paramref name="serviceIds"/> — các Id dịch vụ; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách dòng gán (không theo dõi, mỗi dịch vụ tối đa MỘT dòng — <c>UX_HotelServiceBinding_HotelId_ServiceId</c>). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="serviceIds">Các Id dịch vụ cần tra.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng gán của những dịch vụ đang gán.</returns>
    Task<List<HotelServiceBinding>> GetByServiceIdsAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default);
}

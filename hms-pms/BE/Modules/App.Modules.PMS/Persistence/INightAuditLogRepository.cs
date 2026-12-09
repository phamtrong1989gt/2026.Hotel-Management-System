using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="NightAuditLog"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>; MOD-11 · F-11-02 / 03 / 04). CHỈ GHI THÊM (R-11-02-52, R-11-04-2): dịch vụ chỉ dùng <c>AddAsync</c> và hàm đọc; KHÔNG sửa, KHÔNG xoá.
/// Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request; theo Id thuộc khách sạn khác ⇒ 403 (H1).
/// </summary>
public interface INightAuditLogRepository : IEntityBaseRepository<NightAuditLog>, IRoutedRepository<INightAuditLogRepository>
{
    /// <summary>
    /// Hàm làm gì: dòng nhật ký MỚI NHẤT (<c>Id</c> lớn nhất) của khách sạn đang làm việc (R-11-03-4, R-11-04-18). Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: dòng hoặc <c>null</c> khi khách sạn chưa có dòng nào. Tác dụng phụ: một lần đọc CSDL, không theo dõi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng mới nhất hoặc null.</returns>
    Task<NightAuditLog?> GetLatestAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: dòng Close MỚI NHẤT chưa bị Mở lại (dòng Close có dòng Reopen LIỀN SAU trong các dòng Close / Reopen là đã bị mở lại; dòng SetDate không che — R-11-02-14, R-11-02-44).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: dòng hoặc <c>null</c>. Tác dụng phụ: một lần đọc CSDL (tối đa 200 dòng Close / Reopen mới nhất), không theo dõi.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng Close chưa bị mở lại hoặc null.</returns>
    Task<NightAuditLog?> GetLatestOpenCloseAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: dòng Close MỚI NHẤT có <c>Date</c> NHỎ HƠN <paramref name="date"/> (mốc <c>DayStartAt</c> của ngày <paramref name="date"/>, R-11-02-14). Tham số: <paramref name="date"/> — ngày D; <paramref name="ct"/> — token huỷ.
    /// Trả về: dòng hoặc <c>null</c>. Tác dụng phụ: một lần đọc CSDL, không theo dõi.
    /// </summary>
    /// <param name="date">Ngày D.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng Close trước D hoặc null.</returns>
    Task<NightAuditLog?> GetLatestCloseBeforeAsync(DateTime date, CancellationToken ct = default);
}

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

    /// <summary>
    /// Hàm làm gì: đọc RIÊNG cột ảnh logo nhúng (<c>LogoImage</c>) của MỘT khách sạn — một câu SELECT một cột theo Id, không theo dõi thực thể (các lần đọc cả dòng <see cref="Hotel"/> KHÔNG kéo cột này).
    /// Tham số: <paramref name="hotelId"/> — Id khách sạn; <paramref name="ct"/> — token huỷ. Trả về: chuỗi `data:image/…;base64,…` hoặc <c>null</c> (không có logo / không có khách sạn). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="hotelId">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chuỗi ảnh hoặc <c>null</c>.</returns>
    Task<string?> GetLogoImageAsync(int hotelId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đặt ảnh logo nhúng cho khách sạn ĐANG THEO DÕI (đã nạp bằng truy vấn có theo dõi) — chỉ đánh dấu cột <c>LogoImage</c> đổi, ghi cùng lần <c>SaveChanges</c> / cùng câu UPDATE với các cột khác (không nạp ảnh cũ). Tham số: <paramref name="hotel"/> — khách sạn đang theo dõi;
    /// <paramref name="image"/> — chuỗi ảnh đã kiểm (<c>null</c> = xoá logo). Trả về: không. Tác dụng phụ: đổi trạng thái theo dõi (chưa lưu).
    /// </summary>
    /// <param name="hotel">Khách sạn đang theo dõi.</param>
    /// <param name="image">Chuỗi ảnh đã kiểm hoặc <c>null</c>.</param>
    void SetLogoImage(Hotel hotel, string? image);
}

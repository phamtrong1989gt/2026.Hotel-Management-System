namespace App.Modules.PMS.Domain;

/// <summary>
/// Ảnh logo nhúng của khách sạn (<c>dbo.Hotel.LogoImage</c> nvarchar(max) — F-02-01 R-02-01-9, decisions #29), tách thành thực thể PHỤ CHIA SẺ BẢNG với <see cref="Hotel"/> (table splitting): các lần đọc cả dòng <see cref="Hotel"/>
/// (≈ 70 chỗ ở dịch vụ khác, đường nóng) KHÔNG kéo cột này — chỉ nạp khi truy vấn riêng <c>Set&lt;HotelLogoImage&gt;()</c> hoặc <c>Include</c>. <see cref="Id"/> chính là <c>Hotel.Id</c>. Không ghi nhật ký nội dung ảnh.
/// </summary>
public class HotelLogoImage
{
    /// <summary>Khoá = <c>Hotel.Id</c> (cùng một dòng của bảng <c>Hotel</c>).</summary>
    public int Id { get; set; }

    /// <summary>Ảnh dạng <c>data:image/png;base64,…</c> hoặc <c>data:image/jpeg;base64,…</c>; <c>null</c> = không có logo. Luật ở <c>HotelLogoImageRules</c>.</summary>
    public string? Image { get; set; }
}

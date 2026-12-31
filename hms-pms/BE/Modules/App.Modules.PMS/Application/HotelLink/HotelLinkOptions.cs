namespace App.Modules.PMS.Application.HotelLink;

/// <summary>
/// Cấu hình máy chủ cho bộ gọi Hotel Link (mục <c>Pms:HotelLink</c>, khai ở <c>.env</c>). Tên đăng nhập / mật khẩu API là MỘT cặp chung của cả hệ thống (A-255):
/// không hiện ở màn, không vào nhật ký.
/// </summary>
public sealed class HotelLinkOptions
{
    public const string Section = "Pms:HotelLink";

    /// <summary>Địa chỉ gốc; HTTP chỉ được khi chạy Development và trỏ về máy nội bộ (R-16-01-15).</summary>
    public string BaseUrl { get; set; } = "https://api.hotellinksolutions.com/v2/external/";

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>Địa chỉ công khai của API, dùng dựng địa chỉ webhook; trống = địa chỉ của chính yêu cầu (R-16-01-13).</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    /// <summary>Giãn cách tối thiểu giữa hai lần gọi của một khách sạn, giây (R-16-01-19).</summary>
    public int CallGapSeconds { get; set; } = 3;

    /// <summary>Đủ địa chỉ, tên đăng nhập, mật khẩu (R-16-01-3).</summary>
    public bool IsComplete => !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrWhiteSpace(Password);
}

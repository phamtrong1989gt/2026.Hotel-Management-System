namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Cấu hình khai báo lưu trú HIỆN HÀNH của khách sạn đang mở (F-07-05 M1): bảy tham số (kế thừa <see cref="DeclarationSettingValuesDTO"/>), cờ «đang dùng mặc định», giá trị mặc định và các bộ chuyển đổi đã cài.
/// </summary>
public class DeclarationSettingDTO : DeclarationSettingValuesDTO
{
    /// <summary>Khách sạn của bản đọc (suy từ vai trò, A-83) — CHỈ trả về để giao diện nhận ra khách sạn đổi giữa chừng (dừng Lưu, không gộp bản của khách sạn khác — A-145, khuôn NotificationSetting); lệnh Lưu KHÔNG nhận.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn đang mở.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary><c>true</c> khi khách sạn CHƯA có hàng cấu hình: bảy giá trị là mặc định (R-07-05-3).</summary>
    public bool IsDefault { get; set; }

    /// <summary>Ngày sửa gần nhất (trống khi chưa có hàng hoặc hàng chưa sửa).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Bảy giá trị mặc định (R-07-05-11).</summary>
    public DeclarationSettingValuesDTO Defaults { get; set; } = new();

    /// <summary>Các bộ chuyển đổi định dạng đã cài (R-07-05-10).</summary>
    public List<DeclarationSettingFormatOptionDTO> FormatOptions { get; set; } = [];
}

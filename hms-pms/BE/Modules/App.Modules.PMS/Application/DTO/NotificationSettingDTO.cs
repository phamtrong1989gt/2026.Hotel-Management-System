namespace App.Modules.PMS.Application.DTO;

/// <summary>Tham số gửi thông báo hiện hành của khách sạn đang mở kèm giá trị mặc định (GET GetSetting; R-14-03-21). <see cref="IsDefault"/> = <c>true</c> khi khách sạn chưa lưu hàng nào.</summary>
public class NotificationSettingDTO : NotificationSettingValuesDTO
{
    /// <summary>Khách sạn của bản đọc (suy từ vai trò, A-83) — CHỈ trả về để giao diện nhận ra khách sạn đổi giữa chừng; lệnh Lưu không nhận.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn đang mở.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Chưa có hàng đã lưu — đang dùng giá trị mặc định.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Chín giá trị mặc định (ghi chú dưới ô).</summary>
    public NotificationSettingValuesDTO Defaults { get; set; } = new();
}

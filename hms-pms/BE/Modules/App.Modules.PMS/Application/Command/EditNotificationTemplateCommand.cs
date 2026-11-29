using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa mẫu thông báo. <c>Code</c> / <c>TriggerCode</c> / <c>Channel</c> chỉ để TỪ CHỐI khi gửi lên khác bản lưu (IMMUTABLE_FIELD); bỏ trống thì giữ nguyên. <c>RowVersion</c> = giá trị đã nạp (R-14-01-17).
/// KHÔNG có <c>HotelId</c> (giá trị client gửi bị bỏ qua — R-14-01-1).
/// </summary>
public class EditNotificationTemplateCommand
{
    private string? _code;
    private string _name = string.Empty;

    /// <summary>Id mẫu.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id mẫu không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã đã nạp (không đổi được).</summary>
    public string? Code
    {
        get => _code;
        set => _code = string.IsNullOrWhiteSpace(value) ? null : NotificationTemplateRules.NormalizeCode(value);
    }

    /// <summary>Loại đã nạp (không đổi được).</summary>
    public ENotificationTriggerCode? TriggerCode { get; set; }

    /// <summary>Kênh đã nạp (không đổi được).</summary>
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Tên — cắt khoảng trắng hai đầu.</summary>
    [Required(ErrorMessage = NotificationTemplateRules.NameRequiredMessage)]
    [MaxLength(NotificationTemplateRules.NameMaxLength, ErrorMessage = NotificationTemplateRules.NameLengthMessage)]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tiêu đề.</summary>
    public string? Subject { get; set; }

    /// <summary>Nội dung.</summary>
    [Required(ErrorMessage = "Nội dung không được để trống")]
    public string BodyTemplate { get; set; } = string.Empty;

    /// <summary>Hoạt động — bắt buộc, không mặc định (thiếu trường không được lặng lẽ tắt mẫu).</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? IsActive { get; set; }

    /// <summary>Phiên bản hàng đã nạp.</summary>
    [Required(ErrorMessage = "Thiếu phiên bản của mẫu, hãy nạp lại")]
    public byte[]? RowVersion { get; set; }

    /// <summary>Đã xác nhận cảnh báo thiếu <c>{{OptOutText}}</c> (R-14-01-12).</summary>
    public bool ConfirmMissingOptOut { get; set; }

    /// <summary>Đã xác nhận tắt mẫu đang được quy tắc hoạt động dùng (R-14-01-13).</summary>
    public bool ConfirmDeactivate { get; set; }
}

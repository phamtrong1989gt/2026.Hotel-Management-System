using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa quy tắc thông báo. <c>TriggerCode</c> / <c>Channel</c> chỉ để TỪ CHỐI khi gửi lên khác bản lưu (IMMUTABLE_FIELD, R-14-02-3); bỏ trống thì giữ nguyên. KHÔNG có <c>HotelId</c> (giá trị client gửi bị bỏ qua — R-14-02-1).
/// </summary>
public class EditNotificationRuleCommand
{
    /// <summary>Id quy tắc.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id quy tắc không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Loại đã nạp (không đổi được).</summary>
    public ENotificationTriggerCode? TriggerCode { get; set; }

    /// <summary>Kênh đã nạp (không đổi được).</summary>
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Mẫu được dùng (R-14-02-5, -72).</summary>
    [Required(ErrorMessage = NotificationRuleRules.TemplateRequiredMessage)]
    public int? TemplateId { get; set; }

    /// <summary>Số nhắc trước (R-14-02-7); trống ở loại không dùng.</summary>
    public int? LeadOffset { get; set; }

    /// <summary>Giờ gửi HH:mm (R-14-02-8); trống ở loại không dùng.</summary>
    public string? SendAtTime { get; set; }

    /// <summary>Hoạt động — bắt buộc, không mặc định (thiếu trường không được lặng lẽ tắt quy tắc).</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? IsActive { get; set; }

    /// <summary>
    /// Mốc của quy tắc lúc giao diện ĐỌC LẠI ngay trước khi Lưu: <c>UpdatedDate</c>, quy tắc chưa sửa lần nào thì <c>CreatedDate</c> — lệch bản đang lưu ⇒ ERR-STATE «tải lại», không ghi đè lặng lẽ (A-140 C2;
    /// bảng không có cột phiên bản nên so <c>UpdatedDate</c> theo tick). Bắt buộc, không mặc định (lessons #13). Giao diện gửi NGUYÊN chuỗi nhận từ máy chủ.
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Đã xác nhận các cảnh báo của R-14-02-9 và R-14-02-18.</summary>
    public bool ConfirmWarnings { get; set; }
}

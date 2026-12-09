using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Kết quả của MỘT dòng nhật ký gửi thông báo (MOD-14, BR-M14-052, R-14-04-5; <c>enums.md</c> ENotificationLogStatus, <c>tinyint</c>). Cột <see cref="NotificationLog.Status"/> giữ kiểu <c>byte</c> (entity dùng chung, KHÔNG sửa cột — luật entity-reuse) và đổi qua enum này.
/// <see cref="Pending"/> giữ số của enum cũ nhưng KHÔNG BAO GIỜ được ghi (CK_NotificationLog_Status chỉ cho 1..4).
/// </summary>
[CategoryEnum]
public enum ENotificationLogStatus : byte
{
    /// <summary>Đang chờ — KHÔNG ghi (R-14-04-5).</summary>
    [Display(Name = "Đang chờ")]
    Pending = 0,

    /// <summary>Đã gửi (Email / SMS lõi đã nhận; Internal đã tạo cảnh báo).</summary>
    [Display(Name = "Đã gửi")]
    Sent = 1,

    /// <summary>Gửi lỗi.</summary>
    [Display(Name = "Gửi lỗi")]
    Failed = 2,

    /// <summary>Bỏ qua kèm lý do.</summary>
    [Display(Name = "Bỏ qua")]
    Skipped = 3,

    /// <summary>Thư trả lại.</summary>
    [Display(Name = "Thư trả lại")]
    Bounced = 4,
}

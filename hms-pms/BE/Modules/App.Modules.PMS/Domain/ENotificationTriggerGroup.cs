using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nhóm của loại thông báo (bảng "Danh mục loại thông báo", SRS MOD-14 <c>01_quy-tac-chung.md</c>) — chỉ dùng ở danh mục cố định trong mã, KHÔNG lưu CSDL.
/// </summary>
public enum ENotificationTriggerGroup
{
    /// <summary>Thông báo giao dịch.</summary>
    [Display(Name = "Giao dịch")]
    Transaction = 1,

    /// <summary>Nhắc và tiếp thị (cần kiểm đồng ý; được dùng <c>{{OptOutText}}</c>).</summary>
    [Display(Name = "Nhắc và tiếp thị")]
    ReminderMarketing = 2,

    /// <summary>Cảnh báo vận hành nội bộ.</summary>
    [Display(Name = "Vận hành")]
    Operations = 3,
}

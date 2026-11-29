using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Đơn vị số nhắc trước (<c>LeadOffset</c>) của một loại thông báo (R-14-02-7) — chỉ dùng ở danh mục cố định trong mã và DTO danh mục, KHÔNG lưu CSDL.
/// </summary>
public enum ENotificationLeadUnit
{
    /// <summary>Loại không dùng số nhắc (gửi ngay khi có sự kiện).</summary>
    [Display(Name = "Không dùng")]
    None = 0,

    /// <summary>Số ngày trước ngày nhận / ngày sinh.</summary>
    [Display(Name = "Ngày")]
    Day = 1,

    /// <summary>Số phút trước giờ chuẩn trả phòng / hạn giữ phòng.</summary>
    [Display(Name = "Phút")]
    Minute = 2,
}

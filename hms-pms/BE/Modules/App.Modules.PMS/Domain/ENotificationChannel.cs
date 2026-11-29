using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Kênh gửi thông báo (<c>tinyint</c>; dùng chung MOD-03 và MOD-14, BR-M03-073, enums.md ◐ tên giá trị trong mã do AI đặt). MOD-03 chỉ lưu <see cref="Email"/> và <see cref="Sms"/>
/// (CHECK <c>Channel IN (0, 1)</c>); <see cref="Internal"/> chỉ MOD-14 dùng. Giá trị mới chỉ thêm ở cuối, không đổi số (CR-02).
/// </summary>
[CategoryEnum]
public enum ENotificationChannel : byte
{
    /// <summary>Thư điện tử.</summary>
    [Display(Name = "Email")]
    Email = 0,

    /// <summary>Tin nhắn SMS.</summary>
    [Display(Name = "SMS")]
    Sms = 1,

    /// <summary>Kênh nội bộ (chỉ MOD-14).</summary>
    [Display(Name = "Nội bộ")]
    Internal = 2,
}

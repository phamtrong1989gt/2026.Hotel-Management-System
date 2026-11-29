using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nguồn ghi nhận đồng ý nhận thông báo (MOD-03, BR-M03-168, D89; enums.md ◐ tên giá trị do AI đặt). CSDL lưu CHUỖI mã của SRS (<see cref="ConsentSourceCodes"/>), không lưu số;
/// giá trị mới chỉ thêm ở cuối (CR-02) và phải nới CHECK của bảng.
/// </summary>
[CategoryEnum]
public enum EConsentSource
{
    /// <summary>Hộp thoại Đồng ý nhận thông báo (<c>HOP_THOAI</c>).</summary>
    [Display(Name = "Hộp thoại")]
    ConsentDialog = 1,

    /// <summary>Ô tick ở form thêm khách (<c>FORM_KHACH</c>).</summary>
    [Display(Name = "Form thêm khách")]
    GuestForm = 2,

    /// <summary>Ô tick ở hộp Check-in của MOD-06 (<c>CHECK_IN</c>).</summary>
    [Display(Name = "Hộp Check-in")]
    CheckIn = 3,
}

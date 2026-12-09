using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hình thức thanh toán ghi trên hoá đơn (BR-M09-029, BR-M09-147, R-09-01-30) — bắt buộc chọn, không có mặc định ở CSDL (<c>tinyint</c>; MOD-09 · F-09-01…03, <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02). Cột của <see cref="EInvoice"/> ĐÃ CÓ lưu kiểu <c>byte</c> (#33, không sửa cột) — dịch vụ đổi qua lại khi đọc / ghi.
/// Gói categoryData tự suy (R63) nuôi ô chọn và cột của màn hoá đơn.
/// </summary>
[CategoryEnum]
public enum EPaymentMethodType : byte
{
    /// <summary>Tiền mặt.</summary>
    [Display(Name = "Tiền mặt")]
    TienMat = 0,

    /// <summary>Chuyển khoản.</summary>
    [Display(Name = "Chuyển khoản")]
    ChuyenKhoan = 1,
}

using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại hoá đơn (BR-M09-029, R-09-01-29) (<c>tinyint</c>; MOD-09 · F-09-01…03, <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02). Cột của <see cref="EInvoice"/> ĐÃ CÓ lưu kiểu <c>byte</c> (#33, không sửa cột) — dịch vụ đổi qua lại khi đọc / ghi.
/// Gói categoryData tự suy (R63) nuôi ô chọn và cột của màn hoá đơn.
/// </summary>
[CategoryEnum]
public enum EInvoiceType : byte
{
    /// <summary>Hoá đơn giá trị gia tăng (mặc định).</summary>
    [Display(Name = "Hoá đơn GTGT")]
    GTGT = 0,

    /// <summary>Hoá đơn bán hàng.</summary>
    [Display(Name = "Hoá đơn bán hàng")]
    BanHang = 1,
}

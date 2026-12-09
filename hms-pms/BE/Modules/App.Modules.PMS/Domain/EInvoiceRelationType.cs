using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại quan hệ với hoá đơn gốc (BR-M09-067, R-09-03-7, 11) — cột cho phép trống (hoá đơn thường) (<c>tinyint</c>; MOD-09 · F-09-01…03, <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02). Cột của <see cref="EInvoice"/> ĐÃ CÓ lưu kiểu <c>byte</c> (#33, không sửa cột) — dịch vụ đổi qua lại khi đọc / ghi.
/// Gói categoryData tự suy (R63) nuôi ô chọn và cột của màn hoá đơn.
/// </summary>
[CategoryEnum]
public enum EInvoiceRelationType : byte
{
    /// <summary>Hoá đơn điều chỉnh — tổng có thể âm hoặc 0; phát hành ⇒ gốc sang Adjusted.</summary>
    [Display(Name = "Điều chỉnh")]
    Adjustment = 0,

    /// <summary>Hoá đơn thay thế — tổng phải lớn hơn 0; phát hành ⇒ gốc sang Replaced.</summary>
    [Display(Name = "Thay thế")]
    Replacement = 1,
}

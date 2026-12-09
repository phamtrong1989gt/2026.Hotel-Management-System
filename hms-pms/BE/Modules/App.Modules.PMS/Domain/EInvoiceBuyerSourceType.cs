using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nguồn người mua của hoá đơn (BR-M09-025…027, R-09-01-19…28) (<c>tinyint</c>; MOD-09 · F-09-01…03, <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02). Cột của <see cref="EInvoice"/> ĐÃ CÓ lưu kiểu <c>byte</c> (#33, không sửa cột) — dịch vụ đổi qua lại khi đọc / ghi.
/// Gói categoryData tự suy (R63) nuôi ô chọn và cột của màn hoá đơn.
/// </summary>
[CategoryEnum]
public enum EInvoiceBuyerSourceType : byte
{
    /// <summary>Nhập tay (kể cả điền sẵn từ thông tin khách của bill) — <c>BuyerSourceId</c> trống.</summary>
    [Display(Name = "Nhập tay")]
    Manual = 0,

    /// <summary>Đối tác — <c>BuyerSourceId</c> là mã <see cref="Partner"/>; bắt buộc mã số thuế và địa chỉ (R-09-01-20).</summary>
    [Display(Name = "Đối tác")]
    Partner = 1,

    /// <summary>Khách cá nhân — <c>BuyerSourceId</c> là mã <see cref="Customer"/>.</summary>
    [Display(Name = "Khách")]
    Customer = 2,
}

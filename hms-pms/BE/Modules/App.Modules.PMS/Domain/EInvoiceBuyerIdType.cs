using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại giấy tờ của người mua (BR-M09-129, R-09-01-23, 24) — cột cho phép trống, giá trị bắt đầu từ 1 (<c>tinyint</c>; MOD-09 · F-09-01…03, <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02). Cột của <see cref="EInvoice"/> ĐÃ CÓ lưu kiểu <c>byte</c> (#33, không sửa cột) — dịch vụ đổi qua lại khi đọc / ghi.
/// Gói categoryData tự suy (R63) nuôi ô chọn và cột của màn hoá đơn.
/// </summary>
[CategoryEnum]
public enum EInvoiceBuyerIdType : byte
{
    /// <summary>Căn cước / CCCD — số tối đa 12 ký tự.</summary>
    [Display(Name = "Căn cước")]
    CitizenId = 1,

    /// <summary>Hộ chiếu — số tối đa 20 ký tự.</summary>
    [Display(Name = "Hộ chiếu")]
    Passport = 2,
}

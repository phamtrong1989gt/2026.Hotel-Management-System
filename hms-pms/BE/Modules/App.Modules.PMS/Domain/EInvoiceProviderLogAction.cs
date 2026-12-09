using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hành động gọi nhà cung cấp ở nhật ký <see cref="EInvoiceProviderLog"/> (BR-M09-013, BR-M09-134, R-09-02-33) (<c>tinyint</c>; MOD-09 · F-09-01…03, <c>_architecture/enums.md</c>; giá trị mới chỉ thêm ở cuối — CR-02). Cột của <see cref="EInvoice"/> ĐÃ CÓ lưu kiểu <c>byte</c> (#33, không sửa cột) — dịch vụ đổi qua lại khi đọc / ghi.
/// Gói categoryData tự suy (R63) nuôi ô chọn và cột của màn hoá đơn.
/// </summary>
[CategoryEnum]
public enum EInvoiceProviderLogAction : byte
{
    /// <summary>Tạo nháp ở nhà cung cấp (bộ chuyển đổi hai bước).</summary>
    [Display(Name = "Tạo nháp")]
    Create = 0,

    /// <summary>Ký; lệnh một bước gộp tạo, ký, phát hành cũng ghi Sign.</summary>
    [Display(Name = "Ký")]
    Sign = 1,

    /// <summary>Gửi riêng.</summary>
    [Display(Name = "Gửi")]
    Send = 2,

    /// <summary>Huỷ hoá đơn đã phát hành.</summary>
    [Display(Name = "Huỷ")]
    Cancel = 3,

    /// <summary>Phát hành hoá đơn điều chỉnh.</summary>
    [Display(Name = "Điều chỉnh")]
    Adjust = 4,

    /// <summary>Phát hành hoá đơn thay thế.</summary>
    [Display(Name = "Thay thế")]
    Replace = 5,

    /// <summary>Tra cứu (đối soát).</summary>
    [Display(Name = "Tra cứu")]
    Query = 6,

    /// <summary>Xem trước hoá đơn nháp — chỉ dòng tóm tắt, không nội dung file.</summary>
    [Display(Name = "Xem trước nháp")]
    PreviewDraft = 7,

    /// <summary>Xem hoá đơn đã phát hành — chỉ dòng tóm tắt.</summary>
    [Display(Name = "Xem hoá đơn")]
    ViewIssued = 8,
}

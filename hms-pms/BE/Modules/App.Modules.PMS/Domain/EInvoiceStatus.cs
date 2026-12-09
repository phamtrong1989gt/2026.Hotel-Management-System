using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Trạng thái hoá đơn điện tử (<c>tinyint</c>, mặc định 0; MOD-09, SM-02, enums.md; giá trị mới chỉ thêm ở cuối — CR-02). Ở module cấu hình CHỈ ĐỌC: tìm hoá đơn <see cref="Signed"/> chưa phát hành (R-09-04-14).
/// Module hoá đơn (#34) gắn <c>[CategoryEnum]</c> — gói categoryData nuôi chip / cột Trạng thái của các màn hoá đơn.
/// </summary>
[CategoryEnum]
public enum EInvoiceStatus : byte
{
    /// <summary>Nháp.</summary>
    [Display(Name = "Nháp")]
    Draft = 0,

    /// <summary>Đã ký, chưa có số hoá đơn.</summary>
    [Display(Name = "Đã ký")]
    Signed = 1,

    /// <summary>Đã phát hành.</summary>
    [Display(Name = "Đã phát hành")]
    Issued = 2,

    /// <summary>Đã huỷ.</summary>
    [Display(Name = "Đã huỷ")]
    Cancelled = 3,

    /// <summary>Đã điều chỉnh.</summary>
    [Display(Name = "Đã điều chỉnh")]
    Adjusted = 4,

    /// <summary>Đã thay thế.</summary>
    [Display(Name = "Đã thay thế")]
    Replaced = 5,
}

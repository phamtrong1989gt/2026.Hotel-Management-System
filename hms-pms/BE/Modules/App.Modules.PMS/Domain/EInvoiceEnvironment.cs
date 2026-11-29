using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nhãn môi trường của cấu hình nhà cung cấp và của hoá đơn (<c>tinyint</c>, cột cho phép trống: dòng cấu hình có nhãn trống được coi là Thử; MOD-09 · F-09-04, enums.md — tên giá trị theo SRS; giá trị mới chỉ thêm ở cuối — CR-02).
/// Gói <c>categoryData.InvoiceEnvironments</c> nuôi ô chọn và cột Môi trường.
/// </summary>
[CategoryEnum]
public enum EInvoiceEnvironment : byte
{
    /// <summary>Thử — hoá đơn phát hành đi vào môi trường thử của nhà cung cấp (màn hình cảnh báo đỏ — R-09-04-20).</summary>
    [Display(Name = "Thử")]
    Thu = 0,

    /// <summary>Thật.</summary>
    [Display(Name = "Thật")]
    That = 1,
}

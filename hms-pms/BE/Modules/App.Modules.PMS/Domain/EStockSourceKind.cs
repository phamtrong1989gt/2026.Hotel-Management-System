using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nguồn dòng của dòng kho tự sinh (F-12-05 R-12-05-21) — TÍNH RA từ <c>Type</c> của dòng kho và dấu <c>Quantity</c> của dòng chi tiết nguồn; chỉ hiển thị, không lọc, không lưu ([AI-PROPOSED] mã máy — decisions #8).
/// </summary>
public enum EStockSourceKind : byte
{
    /// <summary>Export với dòng chi tiết dương.</summary>
    [Display(Name = "Bán hàng")]
    Sale = 0,

    /// <summary>Import với dòng chi tiết âm.</summary>
    [Display(Name = "Trả hàng một phần")]
    PartialReturn = 1,

    /// <summary>Import với dòng chi tiết dương.</summary>
    [Display(Name = "Huỷ giao dịch bán")]
    SaleCancelled = 2,

    /// <summary>Export với dòng chi tiết âm.</summary>
    [Display(Name = "Huỷ giao dịch trả hàng")]
    ReturnCancelled = 3,
}

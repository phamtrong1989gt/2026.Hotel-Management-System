using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Tình trạng tồn của một dòng tồn kho (F-12-01 R-12-01-13, VW-13) — giá trị TÍNH RA, KHÔNG lưu, không có ở <c>enums.md</c> ([AI-PROPOSED] mã máy cho bộ lọc / hàng chip — decisions #8).
/// Xét theo thứ tự khai báo: Đã tắt theo dõi → Tồn âm → Dưới tối thiểu → Vượt tối đa → Bình thường. Giá trị mới chỉ thêm ở cuối (CR-02).
/// </summary>
public enum EStockLevel : byte
{
    /// <summary>Sản phẩm <c>UseWarehouse</c> false (còn dòng cũ — R-12-01-5).</summary>
    [Display(Name = "Đã tắt theo dõi")]
    Disabled = 0,

    /// <summary>Tồn đang hiện nhỏ hơn 0.</summary>
    [Display(Name = "Tồn âm")]
    Negative = 1,

    /// <summary><c>MinimumInventory</c> có giá trị và tồn nhỏ hơn.</summary>
    [Display(Name = "Dưới tối thiểu")]
    BelowMinimum = 2,

    /// <summary><c>MaximumInventory</c> có giá trị và tồn lớn hơn.</summary>
    [Display(Name = "Vượt tối đa")]
    AboveMaximum = 3,

    /// <summary>Còn lại.</summary>
    [Display(Name = "Bình thường")]
    Normal = 4,
}

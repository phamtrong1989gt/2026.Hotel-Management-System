using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại thuế suất trên hoá đơn (<c>tinyint</c>; MOD-09 · F-09-05, enums.md; giá trị mới chỉ thêm ở cuối — CR-02). Cặp hợp lệ với mức thuế: R-09-05-6.
/// Gói <c>categoryData.TaxRateTypes</c> nuôi ô chọn và cột Loại thuế suất. Tên tiếng Việt [AI-PROPOSED] theo bảng ý nghĩa của enums.md (R-09-05-23).
/// </summary>
[CategoryEnum]
public enum ETaxRateType : byte
{
    /// <summary>Thuế suất 0% (chịu thuế) — chỉ ánh xạ với mức 0.</summary>
    [Display(Name = "Thuế suất 0%")]
    Percent0 = 0,

    /// <summary>Thuế suất 5% — chỉ ánh xạ với mức 5.</summary>
    [Display(Name = "Thuế suất 5%")]
    Percent5 = 1,

    /// <summary>Thuế suất 8% — chỉ ánh xạ với mức 8.</summary>
    [Display(Name = "Thuế suất 8%")]
    Percent8 = 2,

    /// <summary>Thuế suất 10% — chỉ ánh xạ với mức 10.</summary>
    [Display(Name = "Thuế suất 10%")]
    Percent10 = 3,

    /// <summary>Không chịu thuế — chỉ ánh xạ với mức 0.</summary>
    [Display(Name = "Không chịu thuế")]
    KCT_KhongChiuThue = 4,

    /// <summary>Không kê khai, không nộp thuế — chỉ ánh xạ với mức 0.</summary>
    [Display(Name = "Không kê khai, không nộp thuế")]
    KKKNT_KhongKeKhai = 5,
}

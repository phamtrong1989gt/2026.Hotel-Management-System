using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nhóm Nghiệp vụ của sổ biến động kho — hàng chip và ô lọc cột của M2 (F-12-02 R-12-02-27; dev chốt 2026-12-13). Mỗi nơi ghi sổ thuộc đúng một nhóm.
/// </summary>
public enum EStockOperationGroup : byte
{
    /// <summary>Import không tự sinh, không chuyển kho.</summary>
    [Display(Name = "Nhập hàng")]
    Receive = 0,

    /// <summary>Mọi dòng tự sinh (có mã dòng chi tiết giao dịch).</summary>
    [Display(Name = "Bán hàng")]
    Sale = 1,

    /// <summary>Dòng có số phiếu chuyển kho.</summary>
    [Display(Name = "Chuyển kho")]
    Transfer = 2,

    /// <summary>Dòng Điều chỉnh (phiếu kiểm kê).</summary>
    [Display(Name = "Kiểm kê")]
    Count = 3,
}

using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Áp dụng của MỘT khách khi sao chép (R-03-08-17).</summary>
public enum ECustomerCopyResult
{
    /// <summary>Đã sao.</summary>
    [Display(Name = "Đã sao")]
    Copied = 1,

    /// <summary>Bỏ qua.</summary>
    [Display(Name = "Bỏ qua")]
    Skipped = 2,

    /// <summary>Lỗi.</summary>
    [Display(Name = "Lỗi")]
    Error = 3,
}

using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Xem trước của MỘT khách khi sao chép (R-03-08-7) — kiểm theo đúng thứ tự giá trị.</summary>
public enum ECustomerCopyOutcome
{
    /// <summary>(1) Khách nguồn đã bị gộp.</summary>
    [Display(Name = "Không sao được vì khách nguồn đã bị gộp")]
    SourceMerged = 1,

    /// <summary>(2) Khách nguồn đã ẩn danh hoá.</summary>
    [Display(Name = "Không sao được vì khách nguồn đã ẩn danh hoá")]
    SourceAnonymized = 2,

    /// <summary>(3) Đích đã có khách trùng cả số giấy tờ và quốc tịch.</summary>
    [Display(Name = "Đã có ở khách sạn đích")]
    AlreadyExists = 3,

    /// <summary>(4) Cảnh báo trùng.</summary>
    [Display(Name = "Cảnh báo trùng")]
    DuplicateWarning = 4,

    /// <summary>(5) Hợp lệ — sẽ tạo.</summary>
    [Display(Name = "Hợp lệ")]
    Valid = 5,
}

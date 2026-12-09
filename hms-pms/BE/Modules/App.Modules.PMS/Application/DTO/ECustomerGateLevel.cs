using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Mức của một vướng GATE-11 (R-03-05-7): Chặn ⇒ dừng; Cảnh báo ⇒ chỉ hiện ở hộp xác nhận.</summary>
public enum ECustomerGateLevel
{
    /// <summary>Chặn.</summary>
    [Display(Name = "Chặn")]
    Block = 1,

    /// <summary>Cảnh báo.</summary>
    [Display(Name = "Cảnh báo")]
    Warn = 2,
}

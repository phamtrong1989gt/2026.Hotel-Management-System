using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Giá trị công tắc của một kênh ở hộp đồng ý. Cả hai ô đều bắt buộc — bỏ trường KHÔNG được hiểu thành «tắt».</summary>
public class CustomerConsentItemCommand
{
    /// <summary>Kênh (Email hoặc SMS).</summary>
    [Required(ErrorMessage = CustomerRules.RequiredMessage)]
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Bật / tắt.</summary>
    [Required(ErrorMessage = CustomerRules.RequiredMessage)]
    public bool? IsAllowed { get; set; }
}

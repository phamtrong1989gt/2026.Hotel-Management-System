using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh «Thêm ba mức phổ biến» (R-09-05-9, -10, -19).</summary>
public class SeedDefaultEInvoiceTaxRateMapCommand
{
    /// <summary>Mã ý định thao tác.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

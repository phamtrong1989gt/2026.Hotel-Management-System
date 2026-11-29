using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh thêm ánh xạ mức thuế (R-09-05-3…7, -19). <c>decimal?</c> / <c>enum?</c> + bắt buộc: không âm thầm 0 / 0%.</summary>
public class CreateEInvoiceTaxRateMapCommand
{
    /// <summary>Mức thuế (%).</summary>
    [Required(ErrorMessage = "Mức thuế không được để trống")]
    public decimal? TaxRate { get; set; }

    /// <summary>Loại thuế suất.</summary>
    [Required(ErrorMessage = "Loại thuế suất không được để trống")]
    public ETaxRateType? TaxRateType { get; set; }

    /// <summary>Mã ý định thao tác.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

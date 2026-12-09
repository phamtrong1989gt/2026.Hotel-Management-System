using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Kiểm tra nháp (R-09-01-40) — POST + RequestId vì lệnh có thể xoá cờ Cần kiểm lại (review vòng 1 mục 14).</summary>
public class EInvoiceValidateCommand
{
    /// <summary>Mã ý định (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã hoá đơn.</summary>
    [Required(ErrorMessage = "Hoá đơn không được để trống")]
    public int? Id { get; set; }
}

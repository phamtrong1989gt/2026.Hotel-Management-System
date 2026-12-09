using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K37 lập nháp điều chỉnh / thay thế (R-09-03-7, 11, 18).</summary>
public class CreateEInvoiceRelationCommand
{
    /// <summary>Mã ý định thao tác (DC-08) — sinh một lần khi mở hộp.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Hoá đơn gốc.</summary>
    [Required(ErrorMessage = "Hoá đơn gốc không được để trống")]
    public int? OriginalId { get; set; }

    /// <summary>Lý do 5…500.</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string? Reason { get; set; }

    /// <summary>Số văn bản thoả thuận (≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Số văn bản tối đa 100 ký tự")]
    public string? AgreementRef { get; set; }

    /// <summary>Ngày văn bản (không sau ngày hệ thống).</summary>
    public DateTime? AgreementDate { get; set; }
}

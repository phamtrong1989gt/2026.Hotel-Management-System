using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Đối soát (thao tác con K40 — R-09-02-20).</summary>
public class EInvoiceReconcileCommand
{
    /// <summary>Mã ý định thao tác (DC-08) — sinh một lần khi mở hộp.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã hoá đơn.</summary>
    [Required(ErrorMessage = "Hoá đơn không được để trống")]
    public int? Id { get; set; }
}

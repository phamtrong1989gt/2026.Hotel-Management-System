using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K40 Phát hành / Thử lại (R-09-02-11…25).</summary>
public class EInvoiceIssueCommand
{
    /// <summary>Mã ý định thao tác (DC-08) — sinh một lần khi mở hộp.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã hoá đơn.</summary>
    [Required(ErrorMessage = "Hoá đơn không được để trống")]
    public int? Id { get; set; }

    /// <summary>«Tôi đã kiểm tra trên cổng của nhà cung cấp rằng hoá đơn chưa được phát hành» (R-09-02-21).</summary>
    public bool? ManualReconcileConfirmed { get; set; }
}

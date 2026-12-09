using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K38 — xoá cứng nháp (1…50 mã, một giao dịch — R-09-01-39).</summary>
public class DeleteEInvoiceDraftCommand
{
    /// <summary>Mã ý định thao tác (DC-08) — sinh một lần khi mở hộp.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã nháp.</summary>
    [Required(ErrorMessage = "Hãy chọn hoá đơn nháp")]
    public List<int>? Ids { get; set; }
}

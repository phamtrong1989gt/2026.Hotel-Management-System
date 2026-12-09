using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Sửa nháp điều chỉnh (thao tác con K37 — R-09-03-8, 9, 18): chỉ bill + lý do / văn bản; KHÔNG dòng nhập tay.</summary>
public class EditEInvoiceAdjustmentCommand
{
    /// <summary>Mã ý định thao tác (DC-08) — sinh một lần khi mở hộp.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã hoá đơn.</summary>
    [Required(ErrorMessage = "Hoá đơn không được để trống")]
    public int? Id { get; set; }

    /// <summary>Dấu cập nhật đã thấy.</summary>
    [Required(ErrorMessage = "Thiếu dấu cập nhật của nháp")]
    public DateTime? ExpectedStamp { get; set; }

    /// <summary>Bill điều chỉnh đã chọn.</summary>
    public List<EInvoiceBillInput>? Bills { get; set; }

    /// <summary>Lý do 5…500.</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string? Reason { get; set; }

    /// <summary>Số văn bản thoả thuận.</summary>
    [MaxLength(100, ErrorMessage = "Số văn bản tối đa 100 ký tự")]
    public string? AgreementRef { get; set; }

    /// <summary>Ngày văn bản.</summary>
    public DateTime? AgreementDate { get; set; }
}

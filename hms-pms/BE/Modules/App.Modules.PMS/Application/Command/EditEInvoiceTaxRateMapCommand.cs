using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh sửa ánh xạ: CHỈ đổi loại thuế suất (R-09-05-13). <see cref="TaxRate"/> tuỳ chọn, chỉ để phát hiện ý đổi mức (bị từ chối).</summary>
public class EditEInvoiceTaxRateMapCommand
{
    /// <summary>Id dòng.</summary>
    public int Id { get; set; }

    /// <summary>Mức thuế client đang giữ (phải bằng giá trị lưu khi gửi).</summary>
    public decimal? TaxRate { get; set; }

    /// <summary>Loại thuế suất mới.</summary>
    [Required(ErrorMessage = "Loại thuế suất không được để trống")]
    public ETaxRateType? TaxRateType { get; set; }

    /// <summary>Mã ý định thao tác.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

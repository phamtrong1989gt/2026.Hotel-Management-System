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

    /// <summary>
    /// Mốc của dòng lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>),
    /// giao diện nạp lại dòng (A-145 — dev chốt: loại thuế suất quyết định loại thuế trên HĐĐT, không ghi đè lặng lẽ). Giao diện gửi lại NGUYÊN chuỗi máy chủ trả; thiếu ⇒ từ chối (không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Mã ý định thao tác.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

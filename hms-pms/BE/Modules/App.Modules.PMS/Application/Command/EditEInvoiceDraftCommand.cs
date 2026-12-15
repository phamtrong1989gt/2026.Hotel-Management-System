using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Sửa nháp (thao tác con K37 — R-09-01-38; cả nháp thay thế — R-09-03-11).</summary>
public class EditEInvoiceDraftCommand
{
    /// <summary>Mã ý định thao tác (DC-08) — sinh một lần khi mở hộp.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã hoá đơn.</summary>
    [Required(ErrorMessage = "Hoá đơn không được để trống")]
    public int? Id { get; set; }

    /// <summary>Dấu cập nhật đã thấy (UpdatedDate ?? CreatedDate) — lệch ⇒ ERR-STATE [AI-PROPOSED, lessons #20].</summary>
    [Required(ErrorMessage = "Thiếu dấu cập nhật của nháp")]
    public DateTime? ExpectedStamp { get; set; }

    /// <summary>Bill sau sửa (thêm / bỏ).</summary>
    [Required(ErrorMessage = "Hãy chọn ít nhất một bill")]
    public List<EInvoiceBillInput>? Bills { get; set; }

    /// <summary>Sửa tay dòng (chỉ áp khi không đổi gộp dòng / bill).</summary>
    [MaxLength(EInvoiceSettingRules.MaxLinesLimit, ErrorMessage = "Hoá đơn tối đa 500 dòng")]
    public List<EInvoiceLineInput>? Lines { get; set; }

    /// <summary>Gộp dòng (bắt buộc gửi — lessons #13).</summary>
    [Required(ErrorMessage = "Tuỳ chọn gộp dòng không được để trống")]
    public bool? LinesMerged { get; set; }

    /// <summary>Gom tiền phòng (trống = giữ giá trị đang lưu).</summary>
    public bool? RoomNightsGrouped { get; set; }

    /// <summary>Điều chỉnh tay (quyết định #39): true = <see cref="Lines"/> là đủ mọi dòng sau điều chỉnh; false = bỏ điều chỉnh, dựng lại từ bill; trống = giữ trạng thái đang lưu.</summary>
    public bool? ManualAdjusted { get; set; }

    /// <summary>Loại hoá đơn.</summary>
    [Required(ErrorMessage = "Loại hoá đơn không được để trống")]
    public EInvoiceType? InvoiceType { get; set; }

    /// <summary>Có mã của cơ quan thuế.</summary>
    [Required(ErrorMessage = "Loại có mã / không mã không được để trống")]
    public bool? HasTaxAuthorityCode { get; set; }

    /// <summary>Hình thức thanh toán (bắt buộc chọn — R-09-01-29).</summary>
    [Required(ErrorMessage = "Hình thức thanh toán không được để trống")]
    public EPaymentMethodType? PaymentMethod { get; set; }

    /// <summary>Người mua.</summary>
    [Required(ErrorMessage = "Hoá đơn chưa có người mua")]
    public EInvoiceBuyerInput? Buyer { get; set; }
}

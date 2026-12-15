using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K37 — lập nháp từ bill (R-09-01-33). Không có <c>HotelId</c> (A-83).</summary>
public class CreateEInvoiceDraftCommand
{
    /// <summary>Mã ý định thao tác (DC-08) — sinh một lần khi mở hộp.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Bill đã chọn.</summary>
    [Required(ErrorMessage = "Hãy chọn ít nhất một bill")]
    public List<EInvoiceBillInput>? Bills { get; set; }

    /// <summary>Vượt trần thì tách k nháp (R-09-01-10); false ⇒ trả LINES_OVER_LIMIT kèm số nhóm.</summary>
    public bool? SplitWhenOverLimit { get; set; }

    /// <summary>Gộp dòng (bắt buộc gửi — lessons #13).</summary>
    [Required(ErrorMessage = "Tuỳ chọn gộp dòng không được để trống")]
    public bool? LinesMerged { get; set; }

    /// <summary>Gom tiền phòng (trống = bật — quyết định #37).</summary>
    public bool? RoomNightsGrouped { get; set; }

    /// <summary>Điều chỉnh tay (quyết định #39): <see cref="Lines"/> là ĐỦ mọi dòng sau điều chỉnh.</summary>
    public bool? ManualAdjusted { get; set; }

    /// <summary>Dòng sau điều chỉnh tay.</summary>
    [MaxLength(EInvoiceSettingRules.MaxLinesLimit, ErrorMessage = "Hoá đơn tối đa 500 dòng")]
    public List<EInvoiceLineInput>? Lines { get; set; }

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

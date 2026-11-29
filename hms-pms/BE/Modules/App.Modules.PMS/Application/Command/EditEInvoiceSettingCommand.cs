using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh lưu thiết lập hoá đơn điện tử (PUT EditSetting; R-09-04-28, -33). Số <c>int?</c> + bắt buộc (không âm thầm 0); <see cref="LateInvoiceWarnDays"/> trống được = không cảnh báo (R-09-04-29). Không <c>Id</c> / <c>HotelId</c>.
/// </summary>
public class EditEInvoiceSettingCommand
{
    /// <summary>Số dòng tối đa mỗi hoá đơn.</summary>
    [Required(ErrorMessage = EInvoiceSettingRules.MsgMaxLines)]
    [Range(1, EInvoiceSettingRules.MaxLinesLimit, ErrorMessage = EInvoiceSettingRules.MsgMaxLines)]
    public int? MaxLinesPerInvoice { get; set; }

    /// <summary>Số đơn tối đa mỗi hoá đơn.</summary>
    [Required(ErrorMessage = EInvoiceSettingRules.MsgMaxOrders)]
    [Range(1, EInvoiceSettingRules.MaxOrdersLimit, ErrorMessage = EInvoiceSettingRules.MsgMaxOrders)]
    public int? MaxOrdersPerInvoice { get; set; }

    /// <summary>Số ngày cảnh báo lập chậm; trống = không cảnh báo.</summary>
    [Range(1, EInvoiceSettingRules.LateDaysLimit, ErrorMessage = EInvoiceSettingRules.MsgLateDays)]
    public int? LateInvoiceWarnDays { get; set; }

    /// <summary>Số lần phát hành tối đa.</summary>
    [Required(ErrorMessage = EInvoiceSettingRules.MsgIssueAttempts)]
    [Range(1, EInvoiceSettingRules.IssueAttemptsLimit, ErrorMessage = EInvoiceSettingRules.MsgIssueAttempts)]
    public int? MaxIssueAttempts { get; set; }

    /// <summary>Số năm lưu chứng từ.</summary>
    [Required(ErrorMessage = EInvoiceSettingRules.MsgRetention)]
    [Range(1, EInvoiceSettingRules.RetentionLimit, ErrorMessage = EInvoiceSettingRules.MsgRetention)]
    public int? RetentionYears { get; set; }

    /// <summary>Gửi số giấy tờ người mua lên nhà cung cấp.</summary>
    [Required(ErrorMessage = EInvoiceSettingRules.MsgSendBuyerId)]
    public bool? SendBuyerIdToProvider { get; set; }

    /// <summary>Mã ý định thao tác.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

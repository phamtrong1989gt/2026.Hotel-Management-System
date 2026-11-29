namespace App.Modules.PMS.Application.DTO;

/// <summary>Sáu thiết lập hoá đơn điện tử.</summary>
public class EInvoiceSettingValuesDTO
{
    /// <summary>Số dòng tối đa mỗi hoá đơn.</summary>
    public int MaxLinesPerInvoice { get; set; }

    /// <summary>Số đơn tối đa mỗi hoá đơn.</summary>
    public int MaxOrdersPerInvoice { get; set; }

    /// <summary>Ngày cảnh báo lập chậm; null = không cảnh báo.</summary>
    public int? LateInvoiceWarnDays { get; set; }

    /// <summary>Số lần phát hành tối đa.</summary>
    public int MaxIssueAttempts { get; set; }

    /// <summary>Số năm lưu chứng từ.</summary>
    public int RetentionYears { get; set; }

    /// <summary>Gửi số giấy tờ người mua.</summary>
    public bool SendBuyerIdToProvider { get; set; }
}

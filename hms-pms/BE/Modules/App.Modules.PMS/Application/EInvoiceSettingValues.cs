using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Sáu thiết lập hoá đơn điện tử đã hợp lệ (R-09-04-27, -28).</summary>
/// <param name="MaxLinesPerInvoice">Số dòng tối đa.</param>
/// <param name="MaxOrdersPerInvoice">Số đơn tối đa.</param>
/// <param name="LateInvoiceWarnDays">Ngày cảnh báo lập chậm; null = không cảnh báo.</param>
/// <param name="MaxIssueAttempts">Số lần phát hành tối đa.</param>
/// <param name="RetentionYears">Số năm lưu.</param>
/// <param name="SendBuyerIdToProvider">Gửi số giấy tờ người mua.</param>
public sealed record EInvoiceSettingValues(
    int MaxLinesPerInvoice, int MaxOrdersPerInvoice, int? LateInvoiceWarnDays, int MaxIssueAttempts, int RetentionYears, bool SendBuyerIdToProvider)
{
    /// <summary>Mặc định khi khách sạn chưa có dòng (R-09-04-27).</summary>
    public static EInvoiceSettingValues Defaults { get; } = new(100, 20, 3, 5, 10, false);

    /// <summary>Đọc giá trị từ hàng đã lưu.</summary>
    /// <param name="row">Hàng.</param>
    /// <returns>Sáu giá trị.</returns>
    public static EInvoiceSettingValues From(EInvoiceSetting row) => new(
        row.MaxLinesPerInvoice, row.MaxOrdersPerInvoice, row.LateInvoiceWarnDays, row.MaxIssueAttempts, row.RetentionYears, row.SendBuyerIdToProvider);

    /// <summary>Chép giá trị vào hàng.</summary>
    /// <param name="row">Hàng đích.</param>
    public void ApplyTo(EInvoiceSetting row)
    {
        row.MaxLinesPerInvoice = MaxLinesPerInvoice;
        row.MaxOrdersPerInvoice = MaxOrdersPerInvoice;
        row.LateInvoiceWarnDays = LateInvoiceWarnDays;
        row.MaxIssueAttempts = MaxIssueAttempts;
        row.RetentionYears = RetentionYears;
        row.SendBuyerIdToProvider = SendBuyerIdToProvider;
    }
}

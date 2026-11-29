using App.Modules.PMS.Application.Command;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Hàm THUẦN của thiết lập hoá đơn điện tử: miền từng ô (R-09-04-28) và dòng nhật ký (R-09-04-36).</summary>
public static class EInvoiceSettingRules
{
    /// <summary>Trần trên số dòng.</summary>
    public const int MaxLinesLimit = 500;

    /// <summary>Trần trên số đơn.</summary>
    public const int MaxOrdersLimit = 100;

    /// <summary>Trần trên ngày cảnh báo.</summary>
    public const int LateDaysLimit = 365;

    /// <summary>Trần trên số lần phát hành.</summary>
    public const int IssueAttemptsLimit = 10;

    /// <summary>Trần trên số năm lưu.</summary>
    public const int RetentionLimit = 50;

    /// <summary>Câu miền số dòng.</summary>
    public const string MsgMaxLines = "Số dòng tối đa mỗi hoá đơn phải từ 1 đến 500";

    /// <summary>Câu miền số đơn.</summary>
    public const string MsgMaxOrders = "Số đơn tối đa mỗi hoá đơn phải từ 1 đến 100";

    /// <summary>Câu miền ngày cảnh báo.</summary>
    public const string MsgLateDays = "Số ngày cảnh báo lập chậm phải để trống hoặc từ 1 đến 365";

    /// <summary>Câu miền số lần phát hành.</summary>
    public const string MsgIssueAttempts = "Số lần phát hành tối đa phải từ 1 đến 10";

    /// <summary>Câu miền số năm lưu.</summary>
    public const string MsgRetention = "Thời hạn lưu chứng từ phải từ 1 đến 50 năm";

    /// <summary>Câu thiếu cờ gửi giấy tờ.</summary>
    public const string MsgSendBuyerId = "Gửi số giấy tờ người mua không được để trống";

    /// <summary>Dòng thao tác của mỗi lần lưu thiết lập.</summary>
    public const string SaveOperation = "Lưu thiết lập hoá đơn điện tử";

    private const string Yes = "Có";
    private const string No = "Không";

    /// <summary>
    /// Hàm làm gì: kiểm miền sáu ô và dựng bộ giá trị. Tham số: <paramref name="command"/> — lệnh; <paramref name="values"/> — giá trị khi hợp lệ. Trả về: lỗi OUT_OF_RANGE / REQUIRED đầu tiên hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh lưu.</param>
    /// <param name="values">Giá trị hợp lệ.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static EInvoiceInputError? Validate(EditEInvoiceSettingCommand command, out EInvoiceSettingValues values)
    {
        values = EInvoiceSettingValues.Defaults;
        if (command.MaxLinesPerInvoice is not { } lines || lines < 1 || lines > MaxLinesLimit)
            return OutOfRange(MsgMaxLines, nameof(command.MaxLinesPerInvoice));
        if (command.MaxOrdersPerInvoice is not { } orders || orders < 1 || orders > MaxOrdersLimit)
            return OutOfRange(MsgMaxOrders, nameof(command.MaxOrdersPerInvoice));
        if (command.LateInvoiceWarnDays is { } days && (days < 1 || days > LateDaysLimit))
            return OutOfRange(MsgLateDays, nameof(command.LateInvoiceWarnDays));
        if (command.MaxIssueAttempts is not { } attempts || attempts < 1 || attempts > IssueAttemptsLimit)
            return OutOfRange(MsgIssueAttempts, nameof(command.MaxIssueAttempts));
        if (command.RetentionYears is not { } years || years < 1 || years > RetentionLimit)
            return OutOfRange(MsgRetention, nameof(command.RetentionYears));
        if (command.SendBuyerIdToProvider is not { } send)
            return new(EInvoiceCodes.Required, MsgSendBuyerId, nameof(command.SendBuyerIdToProvider));

        values = new EInvoiceSettingValues(lines, orders, command.LateInvoiceWarnDays, attempts, years, send);
        return null;
    }

    /// <summary>Dòng «nhãn: cũ → mới» cho mỗi ô đổi.</summary>
    /// <param name="before">Trước.</param>
    /// <param name="after">Sau.</param>
    /// <returns>Các dòng.</returns>
    public static List<string> Changed(EInvoiceSettingValues before, EInvoiceSettingValues after)
    {
        var lines = new List<string>();
        Add(lines, "Số dòng tối đa mỗi hoá đơn", before.MaxLinesPerInvoice.ToString(), after.MaxLinesPerInvoice.ToString());
        Add(lines, "Số đơn tối đa mỗi hoá đơn", before.MaxOrdersPerInvoice.ToString(), after.MaxOrdersPerInvoice.ToString());
        Add(lines, "Số ngày cảnh báo lập chậm", before.LateInvoiceWarnDays?.ToString() ?? ChangeLogText.Empty, after.LateInvoiceWarnDays?.ToString() ?? ChangeLogText.Empty);
        Add(lines, "Số lần phát hành tối đa", before.MaxIssueAttempts.ToString(), after.MaxIssueAttempts.ToString());
        Add(lines, "Thời hạn lưu chứng từ (năm)", before.RetentionYears.ToString(), after.RetentionYears.ToString());
        Add(lines, "Gửi số giấy tờ người mua", ChangeLogText.FlagText(before.SendBuyerIdToProvider, Yes, No), ChangeLogText.FlagText(after.SendBuyerIdToProvider, Yes, No));
        return lines;
    }

    private static EInvoiceInputError OutOfRange(string message, string field) => new(EInvoiceCodes.OutOfRange, message, field);

    private static void Add(List<string> lines, string label, string before, string after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            lines.Add($"{label}: {before} → {after}");
    }
}

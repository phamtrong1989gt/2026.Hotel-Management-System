namespace App.Modules.PMS.Application;

/// <summary>Kiểu phát hành của bộ chuyển đổi (khả năng 1): một bước (một lệnh tạo + ký + phát hành) hoặc hai bước (tạo nháp rồi ký) — R-09-02-9, R-09-02-24.</summary>
public enum EInvoiceIssueMode
{
    /// <summary>Một bước.</summary>
    OneStep = 0,

    /// <summary>Hai bước.</summary>
    TwoStep = 1,
}

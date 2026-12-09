namespace App.Modules.PMS.Application;

/// <summary>Mức của một vướng (R-09-01-5): Chặn dừng lệnh, Cảnh báo chỉ hiện.</summary>
public enum EInvoiceIssueLevel
{
    /// <summary>Chặn.</summary>
    Block = 0,

    /// <summary>Cảnh báo.</summary>
    Warn = 1,
}

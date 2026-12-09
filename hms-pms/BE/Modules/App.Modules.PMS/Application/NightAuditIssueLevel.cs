namespace App.Modules.PMS.Application;

/// <summary>
/// Mức của một vướng (R-11-02-9, R-11-02-12), xếp từ nặng đến nhẹ: <see cref="Block"/> (Chặn — không đóng được), <see cref="HighWarning"/> (Cảnh báo cao, mã <c>H</c>), <see cref="ReasonWarning"/> (Cảnh báo cần lý do, mã <c>R</c>), <see cref="Warning"/> (Cảnh báo, mã <c>W</c>).
/// Mọi kiểm của GATE-06 chỉ có mức Chặn (R-11-03-12).
/// </summary>
public enum NightAuditIssueLevel : byte
{
    /// <summary>Chặn.</summary>
    Block = 0,

    /// <summary>Cảnh báo cao (mã <c>H</c> trong <c>CheckSummary</c>).</summary>
    HighWarning = 1,

    /// <summary>Cảnh báo cần lý do (mã <c>R</c>).</summary>
    ReasonWarning = 2,

    /// <summary>Cảnh báo (mã <c>W</c>).</summary>
    Warning = 3,
}

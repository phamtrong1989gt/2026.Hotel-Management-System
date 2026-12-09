namespace App.Modules.PMS.Application;

/// <summary>Một dòng Kết quả kiểm của lần chạy cổng (R-11-02-9): khoá (mã kiểm, module), trạng thái, kết quả (vướng + đếm), thời gian chạy (ms).</summary>
public sealed class NightAuditCheckOutcome
{
    /// <summary>Trạng thái: đạt.</summary>
    public const string StatusPass = "PASS";

    /// <summary>Trạng thái: kiểm ném lỗi (NA-09, tính là Chặn).</summary>
    public const string StatusError = "ERROR";

    /// <summary>Trạng thái: kiểm quá hạn (NA-10, tính là Chặn).</summary>
    public const string StatusTimeout = "TIMEOUT";

    /// <summary>Khoá của kiểm.</summary>
    public required NightAuditCheckDescriptor Descriptor { get; init; }

    /// <summary>Kết quả (vướng của kiểm, hoặc một vướng NA-09 / NA-10 khi lỗi / quá hạn).</summary>
    public required NightAuditCheckResult Result { get; init; }

    /// <summary>Thời gian chạy (ms).</summary>
    public long DurationMs { get; init; }

    /// <summary>Kiểm lỗi (<see cref="StatusError"/>) / quá hạn (<see cref="StatusTimeout"/>); trống = chạy xong.</summary>
    public string? Failure { get; init; }

    /// <summary>Trạng thái: <see cref="StatusError"/> · <see cref="StatusTimeout"/> · mức cao nhất (<c>BLOCK</c> · <c>HIGH</c> · <c>REASON</c> · <c>WARN</c>) · <see cref="StatusPass"/>.</summary>
    public string Status
    {
        get
        {
            if (Failure is not null)
                return Failure;
            foreach (var level in new[] { NightAuditIssueLevel.Block, NightAuditIssueLevel.HighWarning, NightAuditIssueLevel.ReasonWarning, NightAuditIssueLevel.Warning })
            {
                if (Result.CountOf(level) > 0)
                    return NightAuditRules.LevelCode(level);
            }

            return StatusPass;
        }
    }
}

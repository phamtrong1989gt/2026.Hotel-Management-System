namespace App.Modules.PMS.Application;

/// <summary>NA-37 (kiểm sẵn của MOD-11, R-11-02-18): C − D ≥ 2 ngày ⇒ MỘT vướng Cảnh báo cần lý do <c>NGAY_HE_THONG_TRE</c>, người thực hiện trống; không chặn; KHÔNG thuộc danh sách bắt buộc.</summary>
public sealed class NightAuditLagCheck : INightAuditCheck
{
    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(NightAuditRules.CheckLag, NightAuditRules.ModuleNightAudit, NightAuditGate.Close);

    /// <inheritdoc />
    public Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var d = context.BusinessDate.Date;
        var c = context.ClockDate;
        var lag = (int)(c - d).TotalDays;
        if (lag < 2)
            return Task.FromResult(NightAuditCheckResult.Pass());

        var message = $"Ngày hệ thống {NightAuditRules.Day(d)} đang trễ {lag} ngày so với ngày hôm nay {NightAuditRules.Day(c)}. Mọi giao dịch của các ngày đó mang cùng ngày {NightAuditRules.Day(d)}, báo cáo theo ngày bị dồn vào một ngày.";
        return Task.FromResult(NightAuditCheckResult.From([new NightAuditIssue(NightAuditRules.IssueSystemDateLag, message, NightAuditIssueLevel.ReasonWarning)]));
    }
}

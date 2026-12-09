namespace App.Modules.PMS.Application;

/// <summary>
/// NA-01 (kiểm sẵn của MOD-11, R-11-02-17): D &gt; C ⇒ Chặn <c>NGAY_SAU_DONG_VUOT_DONG_HO</c>; D = C ⇒ Cảnh báo <c>DONG_TRUOC_NUA_DEM</c>; D &lt; C ⇒ đạt. C đọc từ <see cref="NightAuditCheckContext.Now"/>
/// (TX-08 đọc sau khi lấy khoá). Không có người thực hiện, không có lối sửa.
/// </summary>
public sealed class NightAuditClockCheck : INightAuditCheck
{
    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(NightAuditRules.CheckClock, NightAuditRules.ModuleNightAudit, NightAuditGate.Close);

    /// <inheritdoc />
    public Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var d = context.BusinessDate.Date;
        var c = context.ClockDate;
        if (d > c)
        {
            var message = $"Ngày hệ thống sau khi đóng {NightAuditRules.Day(d.AddDays(1))} vượt ngày hiện tại cộng một ngày {NightAuditRules.Day(c.AddDays(1))}. Chưa thể đóng ngày {NightAuditRules.Day(d)}.";
            return Task.FromResult(NightAuditCheckResult.From([new NightAuditIssue(NightAuditRules.IssueAfterCloseBeyondClock, message, NightAuditIssueLevel.Block)]));
        }

        if (d == c)
        {
            var message = $"Ngày {NightAuditRules.Day(d)} chưa qua hết theo đồng hồ: sau khi đóng, mọi giao dịch cho tới nửa đêm sẽ mang ngày {NightAuditRules.Day(d.AddDays(1))}.";
            return Task.FromResult(NightAuditCheckResult.From([new NightAuditIssue(NightAuditRules.IssueCloseBeforeMidnight, message, NightAuditIssueLevel.Warning)]));
        }

        return Task.FromResult(NightAuditCheckResult.Pass());
    }
}

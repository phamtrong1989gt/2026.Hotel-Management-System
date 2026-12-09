using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-06 kiểm sẵn (R-11-03-6…8, CF-30 <c>Hotel.ReopenDayWithinHours</c> đọc lúc kiểm): H trống ⇒ không giới hạn; H = 0 ⇒ luôn Chặn; H &gt; 0 ⇒ còn hạn khi now ≤ <c>CreatedDate</c> của dòng Close mới nhất + H giờ (đúng bằng hạn là còn hạn).
/// Dòng mới nhất không phải Close ⇒ đạt ở kiểm này (đã chặn ở <see cref="NightAuditReopenTargetCheck"/>).
/// </summary>
public sealed class NightAuditReopenDeadlineCheck : INightAuditCheck
{
    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(NightAuditRules.IssueReopenExpired, NightAuditRules.ModuleNightAudit, NightAuditGate.Reopen);

    /// <summary>Hàm làm gì: hạn mở lại của dòng Close (R-11-03-7). Tham số: <paramref name="closedAt"/> — giờ đóng; <paramref name="hours"/> — CF-30. Trả về: hạn hoặc <c>null</c> khi không giới hạn / không cho mở lại. Tác dụng phụ: không.</summary>
    /// <param name="closedAt">Giờ đóng.</param>
    /// <param name="hours">CF-30.</param>
    /// <returns>Hạn hoặc null.</returns>
    public static DateTime? Deadline(DateTime closedAt, int? hours) => hours is > 0 ? closedAt.AddHours(hours.Value) : null;

    /// <inheritdoc />
    public Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        if (context.LatestLog is not { Action: ENightAuditAction.Close } latest || context.ReopenDayWithinHours is null)
            return Task.FromResult(NightAuditCheckResult.Pass());

        if (context.ReopenDayWithinHours <= 0)
            return Task.FromResult(NightAuditCheckResult.From([new NightAuditIssue(NightAuditRules.IssueReopenExpired, NightAuditRules.MsgReopenNotAllowed, NightAuditIssueLevel.Block)]));

        var hours = context.ReopenDayWithinHours.Value;
        var deadline = latest.CreatedDate.AddHours(hours);
        if (context.Now <= deadline)
            return Task.FromResult(NightAuditCheckResult.Pass());

        var message = NightAuditRules.ReopenExpiredMessage(latest.Date, latest.CreatedDate, hours, deadline);
        return Task.FromResult(NightAuditCheckResult.From([new NightAuditIssue(NightAuditRules.IssueReopenExpired, message, NightAuditIssueLevel.Block)]));
    }
}

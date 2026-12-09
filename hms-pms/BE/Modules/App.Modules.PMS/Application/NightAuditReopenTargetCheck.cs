using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>GATE-06 kiểm sẵn (R-11-03-4): dòng nhật ký MỚI NHẤT của khách sạn phải là Close (danh sách cho phép — chỉ nhóm Đóng ngày); chưa có dòng / Reopen / SetDate ⇒ Chặn <c>DONG_CUOI_KHONG_PHAI_DONG_NGAY</c>.</summary>
public sealed class NightAuditReopenTargetCheck : INightAuditCheck
{
    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(NightAuditRules.IssueLatestNotClose, NightAuditRules.ModuleNightAudit, NightAuditGate.Reopen);

    /// <inheritdoc />
    public Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
        => Task.FromResult(context.LatestLog is { Action: ENightAuditAction.Close }
            ? NightAuditCheckResult.Pass()
            : NightAuditCheckResult.From([new NightAuditIssue(NightAuditRules.IssueLatestNotClose, NightAuditRules.MsgLatestNotClose, NightAuditIssueLevel.Block)]));
}

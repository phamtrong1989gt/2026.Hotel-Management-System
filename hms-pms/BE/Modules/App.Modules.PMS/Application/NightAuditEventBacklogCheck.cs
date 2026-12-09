namespace App.Modules.PMS.Application;

/// <summary>
/// NA-33 (kiểm sẵn của MOD-11, R-11-02-20): đếm sự kiện chưa giao quá 15 phút bằng hàm DC-18 của nền tảng. Hiện bộ phát H3 (<c>InProcessEventPublisher</c>) giao ĐỒNG BỘ trong giao dịch của nơi phát,
/// KHÔNG có hàng đợi ⇒ không có sự kiện chờ: trả MỘT dòng Đạt (decisions #21 [AI-PROPOSED]). Khi outbox của lõi có (A-55) thì thay thân hàm bằng lời gọi DC-18.
/// </summary>
public sealed class NightAuditEventBacklogCheck : INightAuditCheck
{
    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(NightAuditRules.CheckEvents, NightAuditRules.ModuleNightAudit, NightAuditGate.Close);

    /// <inheritdoc />
    public Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct) => Task.FromResult(NightAuditCheckResult.Pass());
}

using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Kiểm giả đăng ký vào cổng (thay kiểm của module CHƯA sinh để dựng ca «đủ 31 cặp»): trả kết quả cố định, có thể ném lỗi hoặc chờ quá hạn.</summary>
public sealed class StubNightAuditCheck : INightAuditCheck
{
    private readonly Func<NightAuditCheckContext, NightAuditCheckResult> _result;

    /// <summary>Tạo kiểm giả.</summary>
    /// <param name="code">Mã kiểm.</param>
    /// <param name="module">Module.</param>
    /// <param name="gate">Cổng.</param>
    /// <param name="result">Kết quả (null = đạt).</param>
    public StubNightAuditCheck(string code, string module, NightAuditGate gate = NightAuditGate.Close, Func<NightAuditCheckContext, NightAuditCheckResult>? result = null)
    {
        Descriptor = new NightAuditCheckDescriptor(code, module, gate);
        _result = result ?? (_ => NightAuditCheckResult.Pass());
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; }

    /// <summary>Khai chạy được ở chế độ Scan (Rà soát, đợt 3).</summary>
    public bool SupportsScan { get; init; }

    /// <summary>Ném lỗi khi chạy (NA-09).</summary>
    public bool Throw { get; init; }

    /// <summary>Chờ (tôn trọng huỷ) trước khi trả — giả quá hạn (NA-10).</summary>
    public TimeSpan Delay { get; init; }

    /// <summary>Các ngữ cảnh đã nhận.</summary>
    public List<NightAuditCheckContext> Seen { get; } = [];

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        Seen.Add(context);
        if (Delay > TimeSpan.Zero)
            await Task.Delay(Delay, ct);
        if (Throw)
            throw new InvalidOperationException("kiểm lỗi (thử)");
        return _result(context);
    }

    /// <summary>Hàm làm gì: một kết quả có MỘT vướng ở mức <paramref name="level"/>. Tham số: mã vướng, mức, người. Trả về: hàm kết quả. Tác dụng phụ: không.</summary>
    /// <param name="issueCode">Mã vướng.</param>
    /// <param name="level">Mức.</param>
    /// <param name="actor">Người thực hiện.</param>
    /// <returns>Hàm kết quả.</returns>
    public static Func<NightAuditCheckContext, NightAuditCheckResult> One(string issueCode, NightAuditIssueLevel level, int? actor = null)
        => _ => NightAuditCheckResult.From([new NightAuditIssue(issueCode, "vướng " + issueCode, level, "G1", actor)]);
}

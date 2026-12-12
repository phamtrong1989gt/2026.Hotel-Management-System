using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chủ cổng GATE-05 / GATE-06 (MOD-11 đợt 2; R-11-02-9…20, R-11-03-11…14; decisions #13, #20). Thứ tự GATE-05: NA-01 → các kiểm đã đăng ký (theo mã kiểm, module) → NA-37 → NA-33 → NA-32 (sau cùng).
/// Thứ tự GATE-06: <c>DONG_CUOI_KHONG_PHAI_DONG_NGAY</c> → <c>QUA_THOI_HAN_MO_LAI</c> → các kiểm đã đăng ký.
/// <para>Chạy TUẦN TỰ trong DbContext / giao dịch của request (decisions #20 — EF không cho truy vấn song song trên một DbContext); mỗi kiểm hạn CF-12, cả lần CF-31 (huỷ theo hạn): quá hạn ⇒ một vướng Chặn <c>QUA_THOI_GIAN</c> (NA-10),
/// ném lỗi ⇒ một vướng Chặn <c>KIEM_TRA_LOI</c> (NA-09), các kiểm còn lại vẫn chạy (R-11-02-10). NA-09 / NA-10 gắn vào dòng của chính kiểm lỗi (không có dòng riêng, R-11-02-11).</para>
/// </summary>
public sealed class NightAuditGateRunner : INightAuditGateRunner
{
    private readonly IReadOnlyList<INightAuditCheck> _registered;
    private readonly ILogger<NightAuditGateRunner> _logger;

    /// <summary>Hàm làm gì: dựng chủ cổng từ MỌI kiểm đã đăng ký DI. Tham số: <paramref name="registered"/> — các kiểm; <paramref name="logger"/> — log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="registered">Các kiểm đã đăng ký.</param>
    /// <param name="logger">Log.</param>
    public NightAuditGateRunner(IEnumerable<INightAuditCheck> registered, ILogger<NightAuditGateRunner> logger)
    {
        _registered = registered.ToList();
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<NightAuditGateRun> RunAsync(NightAuditCheckContext context, NightAuditGateLimits limits, bool stopAtFirstBlock, CancellationToken ct)
    {
        var total = Stopwatch.StartNew();
        var outcomes = new List<NightAuditCheckOutcome>();
        var stopped = false;

        foreach (var check in Plan(context))
        {
            var outcome = await RunOneAsync(check, context, limits, total, ct);
            outcomes.Add(outcome);
            if (stopAtFirstBlock && outcome.Result.CountOf(NightAuditIssueLevel.Block) > 0)
            {
                stopped = true;
                break;
            }
        }

        if (!stopped && context.Gate == NightAuditGate.Close)
            outcomes.Add(RegistrationOutcome(outcomes, _registered));
        else if (!stopped && context.Operation == Domain.ENightAuditAction.SetDate)
            outcomes.Add(SetDateRegistrationOutcome(context, _registered));

        total.Stop();
        return new NightAuditGateRun { Outcomes = outcomes, DurationMs = total.ElapsedMilliseconds, StoppedAtBlock = stopped };
    }

    /// <inheritdoc />
    public IReadOnlyList<INightAuditCheck> Registered => _registered;

    /// <inheritdoc />
    /// <remarks>[Rule] R-11-06-9, 13, 16: tuần tự (decisions #20, #35); hạn CF-12 mỗi kiểm, CF-31 cả lượt một ngày; lỗi / quá hạn một kiểm không dừng kiểm khác.</remarks>
    public async Task<NightAuditGateRun> RunChecksAsync(IReadOnlyList<INightAuditCheck> checks, NightAuditCheckContext context, NightAuditGateLimits limits, CancellationToken ct)
    {
        var total = Stopwatch.StartNew();
        var outcomes = new List<NightAuditCheckOutcome>(checks.Count);
        foreach (var check in checks)
        {
            ct.ThrowIfCancellationRequested();
            outcomes.Add(await RunOneAsync(check, context, limits, total, ct));
        }

        total.Stop();
        return new NightAuditGateRun { Outcomes = outcomes, DurationMs = total.ElapsedMilliseconds, StoppedAtBlock = false };
    }

    private IEnumerable<INightAuditCheck> Plan(NightAuditCheckContext context)
    {
        var gate = context.Gate;
        var registered = _registered.Where(x => x.Descriptor.Gate == gate)
            .OrderBy(x => x.Descriptor.CheckCode, StringComparer.Ordinal)
            .ThenBy(x => x.Descriptor.Module, StringComparer.Ordinal)
            .ToList();
        if (gate == NightAuditGate.Close)
            return [new NightAuditClockCheck(), .. registered, new NightAuditLagCheck(), new NightAuditEventBacklogCheck()];
        // [Rule] R-11-05-10 (A-135, decisions #38): Sửa ngày hệ thống chạy GATE-06 CHỈ với các kiểm đã đăng ký — hai kiểm sẵn của Mở lại ngày (dòng mới nhất là Close, hạn CF-30) không áp dụng.
        if (context.Operation == Domain.ENightAuditAction.SetDate)
            return registered;
        return [new NightAuditReopenTargetCheck(), new NightAuditReopenDeadlineCheck(), .. registered];
    }

    private async Task<NightAuditCheckOutcome> RunOneAsync(INightAuditCheck check, NightAuditCheckContext context, NightAuditGateLimits limits, Stopwatch total, CancellationToken ct)
    {
        var descriptor = check.Descriptor;
        var remaining = limits.Total - total.Elapsed;
        if (remaining <= TimeSpan.Zero)
            return Failed(descriptor, NightAuditCheckOutcome.StatusTimeout, NightAuditRules.IssueCheckTimeout, 0);

        var budget = remaining < limits.PerCheck ? remaining : limits.PerCheck;
        var watch = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(budget);
        try
        {
            var result = await check.RunAsync(context, deadline.Token);
            return new NightAuditCheckOutcome { Descriptor = descriptor, Result = result, DurationMs = watch.ElapsedMilliseconds };
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Đóng ngày: kiểm {CheckCode} của {Module} quá hạn", descriptor.CheckCode, descriptor.Module);
            return Failed(descriptor, NightAuditCheckOutcome.StatusTimeout, NightAuditRules.IssueCheckTimeout, watch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Đóng ngày: kiểm {CheckCode} của {Module} lỗi", descriptor.CheckCode, descriptor.Module);
            return Failed(descriptor, NightAuditCheckOutcome.StatusError, NightAuditRules.IssueCheckError, watch.ElapsedMilliseconds);
        }
    }

    private static NightAuditCheckOutcome Failed(NightAuditCheckDescriptor descriptor, string status, string issueCode, long durationMs)
        => new()
        {
            Descriptor = descriptor,
            Failure = status,
            DurationMs = durationMs,
            Result = NightAuditCheckResult.From([new NightAuditIssue(issueCode, NightAuditRules.CheckFailedMessage(descriptor.Module), NightAuditIssueLevel.Block)]),
        };

    /// <summary>
    /// [Rule] A-138 (2): GATE-06 của Sửa ngày hệ thống — module trong <see cref="NightAuditRules.RequiredSetDateModules"/> CHƯA đăng ký kiểm GATE-06 nào (module chưa xây, vd MOD-09 #34) ⇒ MỘT vướng
    /// CẢNH BÁO mỗi module (kiểu NA-32 của A-122), KHÔNG chặn; module đã đăng ký thì tự hết cảnh báo.
    /// </summary>
    private static NightAuditCheckOutcome SetDateRegistrationOutcome(NightAuditCheckContext context, IReadOnlyList<INightAuditCheck> registered)
    {
        var watch = Stopwatch.StartNew();
        var owners = registered.Where(x => x.Descriptor.Gate == NightAuditGate.Reopen).Select(x => x.Descriptor.Module).ToHashSet(StringComparer.Ordinal);
        var missing = NightAuditRules.RequiredSetDateModules.Where(m => !owners.Contains(m))
            .Select(m => new NightAuditIssue(NightAuditRules.CheckSetDateRegistration, NightAuditRules.SetDateNotRegisteredMessage(m, context.BusinessDate), NightAuditIssueLevel.Warning))
            .ToList();
        var descriptor = new NightAuditCheckDescriptor(NightAuditRules.CheckSetDateRegistration, NightAuditRules.ModuleNightAudit, NightAuditGate.Reopen);
        return new NightAuditCheckOutcome { Descriptor = descriptor, Result = missing.Count == 0 ? NightAuditCheckResult.Pass() : NightAuditCheckResult.From(missing), DurationMs = watch.ElapsedMilliseconds };
    }

    /// <summary>
    /// [Rule] NA-32 (R-11-02-19) theo A-122 + A-123(2): cặp (mã kiểm, module) bắt buộc chưa có dòng kết quả — module chủ ĐÃ đăng ký ít nhất MỘT kiểm GATE-05 (suy từ các <see cref="INightAuditCheck"/> đã đăng ký DI, không hằng danh sách module)
    /// ⇒ vướng CHẶN; module chủ CHƯA đăng ký kiểm nào (module chưa sinh) ⇒ vướng CẢNH BÁO nêu tên kiểm thiếu. Module sinh xong và đăng ký kiểm thì tự chuyển sang nhánh Chặn.
    /// </summary>
    private static NightAuditCheckOutcome RegistrationOutcome(IReadOnlyList<NightAuditCheckOutcome> outcomes, IReadOnlyList<INightAuditCheck> registered)
    {
        var watch = Stopwatch.StartNew();
        var present = outcomes.Select(x => (x.Descriptor.CheckCode, x.Descriptor.Module)).ToHashSet();
        var ownersWithChecks = registered.Where(x => x.Descriptor.Gate == NightAuditGate.Close).Select(x => x.Descriptor.Module).ToHashSet(StringComparer.Ordinal);
        var missing = NightAuditRules.RequiredClosePairs.Where(x => !present.Contains(x))
            .Select(x => ownersWithChecks.Contains(x.Module)
                ? new NightAuditIssue(NightAuditRules.IssueNotRegistered, NightAuditRules.NotRegisteredMessage(x.CheckCode, x.Module), NightAuditIssueLevel.Block, $"{x.CheckCode} · {NightAuditRules.ModuleName(x.Module)}")
                : new NightAuditIssue(NightAuditRules.IssueNotRegistered, NightAuditRules.NotYetBuiltMessage(x.CheckCode, x.Module), NightAuditIssueLevel.Warning, $"{x.CheckCode} · {NightAuditRules.ModuleName(x.Module)}"))
            .ToList();
        var descriptor = new NightAuditCheckDescriptor(NightAuditRules.CheckRegistration, NightAuditRules.ModuleNightAudit, NightAuditGate.Close);
        return new NightAuditCheckOutcome { Descriptor = descriptor, Result = missing.Count == 0 ? NightAuditCheckResult.Pass() : NightAuditCheckResult.From(missing), DurationMs = watch.ElapsedMilliseconds };
    }
}

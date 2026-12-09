using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Bọc cổng GATE-03 / GATE-04 THẬT của Folio: ghi lại mỗi lần gọi (ngữ cảnh + có TRONG giao dịch hay không) vào nhật ký thứ tự khoá để kiểm Check-out / Huỷ gọi cổng DƯỚI khoá, trong TX-04 / TX-06.
/// <see cref="ForcedIssues"/> có giá trị ⇒ trả thêm các vướng đó (dựng ca chặn không cần gieo dữ liệu tiền).
/// </summary>
public sealed class RecordingFolioCheckoutGate : IFolioCheckoutGate
{
    private readonly IFolioCheckoutGate _inner;
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;

    public RecordingFolioCheckoutGate(IFolioCheckoutGate inner, List<string> journal, Func<bool> inTransaction)
    {
        _inner = inner;
        _journal = journal;
        _inTransaction = inTransaction;
    }

    public List<FolioCheckoutGateRequest> CheckoutCalls { get; } = [];

    public List<FolioCancelGateRequest> CancelCalls { get; } = [];

    public List<bool> CalledInTransaction { get; } = [];

    public List<FolioGateIssue> ForcedIssues { get; } = [];

    public async Task<IReadOnlyList<FolioGateIssue>> CheckCheckoutAsync(FolioCheckoutGateRequest request, CancellationToken ct = default)
    {
        CheckoutCalls.Add(request);
        CalledInTransaction.Add(_inTransaction());
        _journal.Add("gate:GATE-03");
        return [.. await _inner.CheckCheckoutAsync(request, ct), .. ForcedIssues];
    }

    public async Task<IReadOnlyList<FolioGateIssue>> CheckCancelAsync(FolioCancelGateRequest request, CancellationToken ct = default)
    {
        CancelCalls.Add(request);
        CalledInTransaction.Add(_inTransaction());
        _journal.Add("gate:GATE-04");
        return [.. await _inner.CheckCancelAsync(request, ct), .. ForcedIssues];
    }
}

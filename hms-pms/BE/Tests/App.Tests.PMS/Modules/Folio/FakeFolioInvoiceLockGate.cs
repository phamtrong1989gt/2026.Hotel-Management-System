using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>GATE-07 / GATE-09 phần hoá đơn GIẢ: ghi lại bill được hỏi lúc ghi tiền và trả vướng do test quyết định.</summary>
public sealed class FakeFolioInvoiceLockGate : IFolioInvoiceLockGate
{
    /// <summary>Các bill đích đã được hỏi.</summary>
    public List<FolioInvoiceBill> Asked { get; } = [];

    /// <summary>Vướng trả cho lệnh ghi (null = đạt).</summary>
    public FolioInvoiceLockIssue? PostIssue { get; set; }

    /// <inheritdoc />
    public Task<IReadOnlyList<FolioInvoiceLockIssue>> CheckTransactionsAsync(FolioInvoiceLockOperation operation, IReadOnlyCollection<FolioInvoiceLockTransaction> transactions, FolioInvoiceBill? target, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<FolioInvoiceLockIssue>>([]);

    /// <inheritdoc />
    public Task<FolioInvoiceLockIssue?> CheckPostAsync(FolioInvoiceBill target, CancellationToken ct = default)
    {
        Asked.Add(target);
        return Task.FromResult(PostIssue);
    }
}

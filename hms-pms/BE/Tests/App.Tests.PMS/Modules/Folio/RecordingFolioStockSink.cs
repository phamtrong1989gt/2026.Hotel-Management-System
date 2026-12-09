using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Điểm nối kho K59 GIẢ (review đợt 3 · 4): ghi lại sản phẩm được khoá và các dòng sản phẩm của giao dịch vừa chèn (để kiểm dòng kho ÂM của điều chỉnh sau Check-out).</summary>
public sealed class RecordingFolioStockSink : IFolioStockSink
{
    /// <summary>Các lần khoá sản phẩm.</summary>
    public List<int[]> Locked { get; } = [];

    /// <summary>Các giao dịch đã báo (giao dịch, dòng sản phẩm).</summary>
    public List<(Transaction Row, List<TransactionItem> Items)> Inserted { get; } = [];

    /// <inheritdoc />
    public Task LockProductsAsync(IReadOnlyCollection<int> productIds, TimeSpan timeout, CancellationToken ct)
    {
        Locked.Add([.. productIds.Order()]);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task OnTransactionInsertedAsync(Transaction row, IReadOnlyList<TransactionItem> items, CancellationToken ct)
    {
        Inserted.Add((row, [.. items]));
        return Task.CompletedTask;
    }
}

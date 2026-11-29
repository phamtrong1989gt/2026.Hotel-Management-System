using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// Khoá hàng GIẢ của TX-28 (SQLite không hiểu gợi ý khoá của SQL Server — câu lệnh thật được đo ở <c>StockTransferRowLockSqlTests</c>): ghi nhật ký thứ tự gọi + thời hạn + «có đang trong giao dịch»,
/// đọc ngày hệ thống bằng repository thật có phạm vi, và có thể ném «quá hạn khoá» ở từng bước.
/// </summary>
public sealed class FakeStockRowLock : IStockTransferRowLock
{
    private readonly ITimeSystemRepository _timeSystem;
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;

    /// <summary>Hàm làm gì: dựng khoá giả. Tham số: repository ngày hệ thống, sổ ghi thứ tự, hàm hỏi «đang trong giao dịch». Trả về: không.</summary>
    /// <param name="timeSystem">Repository ngày hệ thống.</param>
    /// <param name="journal">Sổ ghi thứ tự gọi.</param>
    /// <param name="inTransaction">Đang trong giao dịch hay không.</param>
    public FakeStockRowLock(ITimeSystemRepository timeSystem, List<string> journal, Func<bool> inTransaction)
    {
        _timeSystem = timeSystem;
        _journal = journal;
        _inTransaction = inTransaction;
    }

    /// <summary>Ném quá hạn khoá khi lấy khoá ngày hệ thống.</summary>
    public bool TimeoutOnSystemDate { get; set; }

    /// <summary>Ném quá hạn khoá khi lấy khoá sản phẩm.</summary>
    public bool TimeoutOnProduct { get; set; }

    /// <summary>Việc chạy sau khi «đã giữ» khoá sản phẩm (mô phỏng sổ đổi trước khi tính tồn).</summary>
    public Action? AfterProductLock { get; set; }

    /// <inheritdoc />
    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"date:{timeout.TotalSeconds}:tx={_inTransaction()}");
        if (TimeoutOnSystemDate)
            throw new StockTransferLockTimeoutException();
        return await _timeSystem.GetBusinessDateAsync(ct);
    }

    /// <inheritdoc />
    public Task<bool> LockProductAsync(int productId, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"product:{productId}:{timeout.TotalSeconds}:tx={_inTransaction()}");
        if (TimeoutOnProduct)
            throw new StockTransferLockTimeoutException();
        AfterProductLock?.Invoke();
        return Task.FromResult(true);
    }
}

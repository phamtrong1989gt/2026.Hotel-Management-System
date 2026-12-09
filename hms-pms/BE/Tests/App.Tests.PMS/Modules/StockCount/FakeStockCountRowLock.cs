using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// Khoá hàng phiếu GIẢ (SQLite không hiểu gợi ý khoá của SQL Server — câu thật đo ở <c>StockCountRowLockSqlTests</c>): ghi «count:{Id}:tx=…» vào CÙNG sổ thứ tự với <c>FakeStockRowLock</c>,
/// trả «có hàng» bằng repository THẬT có phạm vi (phiếu khách sạn khác ⇒ false — như câu thật lọc HotelId).
/// </summary>
public sealed class FakeStockCountRowLock : IStockCountRowLock
{
    private readonly IStockCountRepository _counts;
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;

    /// <summary>Hàm làm gì: dựng khoá giả. Tham số: repository phiếu, sổ thứ tự, hàm hỏi «đang trong giao dịch». Trả về: không.</summary>
    /// <param name="counts">Repository phiếu (có phạm vi).</param>
    /// <param name="journal">Sổ thứ tự khoá dùng chung.</param>
    /// <param name="inTransaction">Đang trong giao dịch hay không.</param>
    public FakeStockCountRowLock(IStockCountRepository counts, List<string> journal, Func<bool> inTransaction)
    {
        _counts = counts;
        _journal = journal;
        _inTransaction = inTransaction;
    }

    /// <summary>Ném quá hạn khoá ở lần khoá thứ <c>n</c> (1-based); 0 = không.</summary>
    public int TimeoutOnCall { get; set; }

    /// <summary>Việc chạy sau khi «đã giữ» khoá phiếu (mô phỏng lệnh khác chen vào giữa các giao dịch).</summary>
    public Action<int>? AfterLock { get; set; }

    private int _calls;

    /// <inheritdoc />
    public async Task<bool> LockStockCountAsync(int stockCountId, TimeSpan timeout, CancellationToken ct = default)
    {
        _calls++;
        _journal.Add($"count:{stockCountId}:tx={_inTransaction()}");
        if (TimeoutOnCall == _calls)
            throw new StockTransferLockTimeoutException();
        var found = await _counts.AnyAsync(x => x.Id == stockCountId, ct);
        AfterLock?.Invoke(_calls);
        return found;
    }
}

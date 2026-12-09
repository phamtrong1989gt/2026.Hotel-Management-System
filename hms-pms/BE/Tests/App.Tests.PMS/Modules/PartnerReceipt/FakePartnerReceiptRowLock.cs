using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// Khoá TX-19 GIẢ (SQLite không có khoá hàng): ghi thứ tự + «đang trong giao dịch?» vào nhật ký chung với khoá Receivable của Folio; trả ngày hệ thống cố định; có MÓC chạy ngay TRƯỚC khoá
/// <c>Partner</c> (giả một phiên khác ghi xen lúc lệnh chờ khoá — R-08-11-30) và cờ hết hạn chờ (ERR-BUSY — R-08-11-34).
/// </summary>
public sealed class FakePartnerReceiptRowLock : IPartnerReceiptRowLock
{
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;
    private readonly DateTime? _date;

    /// <summary>Dựng khoá giả.</summary>
    /// <param name="journal">Nhật ký thứ tự khoá (chung với khoá Receivable).</param>
    /// <param name="inTransaction">Hỏi «đang trong giao dịch?».</param>
    /// <param name="date">Ngày hệ thống trả về (null = chưa có TimeSystem).</param>
    public FakePartnerReceiptRowLock(List<string> journal, Func<bool> inTransaction, DateTime? date)
    {
        _journal = journal;
        _inTransaction = inTransaction;
        _date = date;
    }

    /// <summary>Chờ khoá TimeSystem quá hạn ⇒ ném <see cref="FolioLockTimeoutException"/>.</summary>
    public bool TimeoutOnSystemDate { get; set; }

    /// <summary>Việc chạy ngay trước khoá Partner (null = không móc).</summary>
    public Func<Task>? BeforePartnerLock { get; set; }

    /// <inheritdoc />
    public Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"time:S:tx={_inTransaction()}");
        return TimeoutOnSystemDate ? throw new FolioLockTimeoutException() : Task.FromResult(_date);
    }

    /// <inheritdoc />
    public async Task<bool> LockPartnerAsync(int partnerId, TimeSpan timeout, CancellationToken ct = default)
    {
        if (BeforePartnerLock is not null)
            await BeforePartnerLock();
        _journal.Add($"partner:{partnerId}:X:tx={_inTransaction()}");
        return true;
    }
}

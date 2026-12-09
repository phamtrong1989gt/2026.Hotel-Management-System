using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Khoá hàng GIẢ của test #37 (SQLite không có khoá hàng): ghi nhật ký thứ tự khoá «decl:{id}:tx=…» / «cust:{ids}:tx=…», cho chạy MỘT việc chen ngang ngay trước lần khoá đầu (<see cref="BeforeLock"/> — mô phỏng lệnh khác),
/// và giả bận theo Id (<see cref="BusyIds"/>) hoặc bận khách (<see cref="CustomersBusy"/>).
/// </summary>
public sealed class FakeDeclarationRowLock : IDeclarationRowLock
{
    private readonly Func<bool> _inTransaction;

    /// <summary>Hàm làm gì: dựng khoá giả. Tham số: nhật ký dùng chung; hàm cho biết đang trong giao dịch. Trả về: không.</summary>
    /// <param name="journal">Nhật ký thứ tự khoá.</param>
    /// <param name="inTransaction">Đang trong giao dịch.</param>
    public FakeDeclarationRowLock(List<string> journal, Func<bool> inTransaction)
    {
        Journal = journal;
        _inTransaction = inTransaction;
    }

    /// <summary>Nhật ký thứ tự khoá.</summary>
    public List<string> Journal { get; }

    /// <summary>Việc chen ngang chạy MỘT lần trước lần khoá hồ sơ đầu tiên.</summary>
    public Func<Task>? BeforeLock { get; set; }

    /// <summary>Hồ sơ giả bận (ERR-BUSY).</summary>
    public HashSet<int> BusyIds { get; } = [];

    /// <summary>Khoá chia sẻ khách giả bận.</summary>
    public bool CustomersBusy { get; set; }

    /// <inheritdoc />
    public async Task<bool> LockDeclarationAsync(int stayDeclarationId, TimeSpan timeout, CancellationToken ct = default)
    {
        if (BeforeLock is { } hook)
        {
            BeforeLock = null;
            await hook();
        }

        Journal.Add($"decl:{stayDeclarationId}:tx={_inTransaction()}");
        return !BusyIds.Contains(stayDeclarationId);
    }

    /// <inheritdoc />
    public Task<bool> LockCustomersSharedAsync(IReadOnlyCollection<int> customerIds, TimeSpan timeout, CancellationToken ct = default)
    {
        Journal.Add($"cust:{string.Join(",", customerIds)}:tx={_inTransaction()}");
        return Task.FromResult(!CustomersBusy);
    }
}

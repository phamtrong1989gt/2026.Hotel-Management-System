using System.Data;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>
/// Mô phỏng hai lệnh đồng thời mà bên đang thử THUA ở chỉ mục duy nhất: LẦN chạy giao dịch đầu tiên KHÔNG chạy thân — chèn dòng của bên thắng (đã commit, ngoài giao dịch của bên đang thử) rồi ném vỡ chỉ mục duy nhất;
/// các lần sau chạy giao dịch thật.
/// </summary>
public sealed class InsertBeforeSaveExecutor : ITransactionExecutor
{
    private readonly ITransactionExecutor _inner;
    private Action? _winner;

    /// <summary>Hàm làm gì: bọc bộ chạy giao dịch. Tham số: bộ chạy thật; việc của bên thắng.</summary>
    /// <param name="inner">Bộ chạy thật.</param>
    /// <param name="winner">Việc của bên thắng (chạy một lần).</param>
    public InsertBeforeSaveExecutor(ITransactionExecutor inner, Action winner)
    {
        _inner = inner;
        _winner = winner;
    }

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
        => Take() is { } winner ? Lose<bool>(winner) : _inner.ExecuteInTransactionAsync(action, isolationLevel, cancellationToken);

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
        => Take() is { } winner ? Lose<T>(winner) : _inner.ExecuteInTransactionAsync(func, isolationLevel, cancellationToken);

    private Action? Take()
    {
        var winner = _winner;
        _winner = null;
        return winner;
    }

    private static Task<T> Lose<T>(Action winner)
    {
        winner();
        // SQLite: mã 19 / mở rộng 2067 = vỡ chỉ mục duy nhất — đúng loại IsUniqueViolation của lõi nhận ra.
        return Task.FromException<T>(new DbUpdateException("unique", new Microsoft.Data.Sqlite.SqliteException("UNIQUE constraint failed", 19, 2067)));
    }
}

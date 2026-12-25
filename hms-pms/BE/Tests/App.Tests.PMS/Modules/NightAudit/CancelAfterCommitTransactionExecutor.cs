using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Bộ chạy giao dịch bọc: chạy giao dịch THẬT tới COMMIT rồi mới huỷ <see cref="CancellationTokenSource"/> — giả client đóng tab / request bị huỷ NGAY SAU commit
/// (lúc đó mã phát EV-10 / EV-11 của Đóng ngày / Mở lại ngày chưa chạy).
/// </summary>
public sealed class CancelAfterCommitTransactionExecutor : ITransactionExecutor
{
    private readonly ITransactionExecutor _inner;
    private readonly CancellationTokenSource _cancellation;

    /// <summary>Tạo bộ bọc.</summary>
    /// <param name="inner">Bộ chạy giao dịch thật.</param>
    /// <param name="cancellation">Nguồn token sẽ bị huỷ sau commit.</param>
    public CancelAfterCommitTransactionExecutor(ITransactionExecutor inner, CancellationTokenSource cancellation)
    {
        _inner = inner;
        _cancellation = cancellation;
    }

    /// <inheritdoc />
    public async Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        await _inner.ExecuteInTransactionAsync(action, isolationLevel, cancellationToken);
        await _cancellation.CancelAsync();
    }

    /// <inheritdoc />
    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        var result = await _inner.ExecuteInTransactionAsync(func, isolationLevel, cancellationToken);
        await _cancellation.CancelAsync();
        return result;
    }
}

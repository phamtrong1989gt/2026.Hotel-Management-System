using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>
/// Bọc <see cref="ITransactionExecutor"/> thật và ghi lại mức cô lập của giao dịch ĐANG chạy — để test biết phép đếm quy tắc nằm trong giao dịch nào (SQLite luôn báo Serializable nên không đọc được từ kết nối).
/// </summary>
/// <param name="inner">Bộ chạy giao dịch thật.</param>
public sealed class RecordingTransactionExecutor(ITransactionExecutor inner) : ITransactionExecutor
{
    /// <summary>Mức cô lập nơi gọi đã xin của giao dịch đang chạy; null = đang không ở trong giao dịch nào.</summary>
    public IsolationLevel? Current { get; private set; }

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
        => inner.ExecuteInTransactionAsync(async () =>
        {
            Current = isolationLevel;
            try { await action(); }
            finally { Current = null; }
        }, isolationLevel, cancellationToken);

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
        => inner.ExecuteInTransactionAsync(async () =>
        {
            Current = isolationLevel;
            try { return await func(); }
            finally { Current = null; }
        }, isolationLevel, cancellationToken);
}

using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>Bộ bọc <see cref="ITransactionExecutor"/> ghi lại mức cô lập mỗi lượt xin giao dịch rồi chạy bộ chạy thật.</summary>
public sealed class RecordingTransactionExecutor : ITransactionExecutor
{
    private readonly ITransactionExecutor _inner;

    /// <summary>Hàm làm gì: bọc bộ chạy thật. Tham số: <paramref name="inner"/>. Trả về: không.</summary>
    /// <param name="inner">Bộ chạy giao dịch thật.</param>
    public RecordingTransactionExecutor(ITransactionExecutor inner) => _inner = inner;

    /// <summary>Mức cô lập của từng lượt.</summary>
    public List<IsolationLevel> Levels { get; } = [];

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Levels.Add(isolationLevel);
        return _inner.ExecuteInTransactionAsync(action, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Levels.Add(isolationLevel);
        return _inner.ExecuteInTransactionAsync(func, isolationLevel, cancellationToken);
    }
}

using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>
/// Bọc <see cref="ITransactionExecutor"/> thật: ghi lại mức cô lập nơi gọi đã xin của giao dịch ĐANG chạy, và có thể ném một lỗi thay cho việc chạy giao dịch (mô phỏng deadlock).
/// </summary>
/// <param name="inner">Bộ chạy giao dịch thật.</param>
/// <param name="failure">Lỗi ném thay cho giao dịch; null = chạy thật.</param>
public sealed class NotificationRuleTransactionProbe(ITransactionExecutor inner, Exception? failure = null) : ITransactionExecutor
{
    /// <summary>Mức cô lập của giao dịch đang chạy; null = đang không ở trong giao dịch nào.</summary>
    public IsolationLevel? Current { get; private set; }

    /// <summary>Việc chạy MỘT LẦN ngay trước giao dịch đầu tiên — chỗ để «người khác» commit chen vào sau khi lô đã nạp dòng.</summary>
    public Action? BeforeTransaction { get; set; }

    /// <summary>Mức cô lập của từng giao dịch đã xin, theo thứ tự.</summary>
    public List<IsolationLevel> Requested { get; } = [];

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Requested.Add(isolationLevel);
        RunBefore();
        if (failure != null) return Task.FromException(failure);
        return inner.ExecuteInTransactionAsync(async () =>
        {
            var outer = Current;
            Current = outer ?? isolationLevel;
            try { await action(); }
            finally { Current = outer; }
        }, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Requested.Add(isolationLevel);
        RunBefore();
        if (failure != null) return Task.FromException<T>(failure);
        return inner.ExecuteInTransactionAsync(async () =>
        {
            var outer = Current;
            Current = outer ?? isolationLevel;
            try { return await func(); }
            finally { Current = outer; }
        }, isolationLevel, cancellationToken);
    }

    private void RunBefore()
    {
        var action = BeforeTransaction;
        BeforeTransaction = null;
        action?.Invoke();
    }
}

using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NotificationSetting;

/// <summary>
/// Bộ bọc <see cref="ITransactionExecutor"/> của test tham số gửi thông báo: giao cho bộ chạy thật rồi chạy «việc sau giao dịch» ĐÚNG MỘT LẦN khi giao dịch đầu tiên đã kết thúc —
/// chỗ để «người khác» COMMIT chen vào giữa lúc kiểm trong giao dịch và lúc dịch vụ tính lại cảnh báo.
/// </summary>
public sealed class AfterTransactionExecutor : ITransactionExecutor
{
    private readonly ITransactionExecutor _inner;
    private Action? _after;

    /// <summary>Hàm làm gì: bọc bộ chạy giao dịch. Tham số: <paramref name="inner"/> — bộ chạy được bọc; <paramref name="after"/> — việc chạy một lần sau giao dịch đầu tiên.</summary>
    /// <param name="inner">Bộ chạy được bọc.</param>
    /// <param name="after">Việc chạy một lần.</param>
    public AfterTransactionExecutor(ITransactionExecutor inner, Action after)
    {
        _inner = inner;
        _after = after;
    }

    /// <inheritdoc />
    public async Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        await _inner.ExecuteInTransactionAsync(action, isolationLevel, cancellationToken);
        RunAfter();
    }

    /// <inheritdoc />
    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        var result = await _inner.ExecuteInTransactionAsync(func, isolationLevel, cancellationToken);
        RunAfter();
        return result;
    }

    private void RunAfter()
    {
        var run = _after;
        _after = null;
        run?.Invoke();
    }
}

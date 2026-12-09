using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Bọc <see cref="ITransactionExecutor"/>: chạy <paramref name="onBefore"/> NGAY TRƯỚC khi mở giao dịch kế tiếp (NGOÀI giao dịch ⇒ câu SQL tự commit, như «người khác» đã lưu xong).
/// Dựng ca «hàng bị xoá chen giữa lúc nạp (ngoài giao dịch) và lúc ghi» mà móc ở ĐẦU thân giao dịch không dựng được — móc trong giao dịch bị rollback cùng lỗi ghi nên hàng «sống lại» (A-143, finding Lô 1 «nhánh hàng mất ⇒ NotFound»).
/// </summary>
/// <param name="inner">Bộ chạy giao dịch được bọc.</param>
/// <param name="onBefore">Việc chạy trước khi mở giao dịch.</param>
public sealed class BeforeTransactionHook(ITransactionExecutor inner, Action onBefore) : ITransactionExecutor
{
    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        onBefore();
        return inner.ExecuteInTransactionAsync(action, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        onBefore();
        return inner.ExecuteInTransactionAsync(func, isolationLevel, cancellationToken);
    }
}

using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// Bộ bọc <see cref="ITransactionExecutor"/> của test danh mục ca: chạy <see cref="Before"/> ĐÚNG MỘT LẦN, NGAY TRƯỚC giao dịch ghi đầu tiên (sau khi dịch vụ đã tra <c>RequestId</c>, nạp ca và kiểm đầu vào) rồi mới giao cho bộ chạy thật —
/// chỗ để «người khác» COMMIT chen vào giữa bước nạp và bước ghi (đổi <c>UpdatedDate</c>, chèn ca cùng tên, chèn <c>CommandRequest</c> cùng <c>RequestId</c>) NGOÀI giao dịch của bên đang thử, đúng như hai request thật.
/// </summary>
public sealed class HookTransactionExecutor : ITransactionExecutor
{
    private readonly ITransactionExecutor _inner;
    private Action? _before;

    /// <summary>Hàm làm gì: bọc bộ chạy giao dịch thật. Tham số: <paramref name="inner"/> — bộ chạy thật; <paramref name="before"/> — việc chạy một lần trước giao dịch đầu tiên.</summary>
    /// <param name="inner">Bộ chạy giao dịch thật.</param>
    /// <param name="before">Việc chạy một lần.</param>
    public HookTransactionExecutor(ITransactionExecutor inner, Action before)
    {
        _inner = inner;
        _before = before;
    }

    /// <summary>Hàm làm gì: chạy việc «trước giao dịch» nếu chưa chạy. Trả về: không.</summary>
    public void Before()
    {
        var run = _before;
        _before = null;
        run?.Invoke();
    }

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Before();
        return _inner.ExecuteInTransactionAsync(action, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Before();
        return _inner.ExecuteInTransactionAsync(func, isolationLevel, cancellationToken);
    }
}

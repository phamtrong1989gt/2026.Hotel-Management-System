using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.CatalogStamp;

/// <summary>
/// Bọc <see cref="ITransactionExecutor"/> THẬT cho test danh mục của đợt A-140 (nhóm 1: GuestClass, MeasureUnit, BookingStatus): ghi mức cô lập nơi gọi đã xin cho TỪNG giao dịch, và chạy MỘT việc
/// «người khác ghi chen» ngay TRƯỚC giao dịch đầu tiên — tức là SAU khi dịch vụ / bộ chạy lô đã nạp và kiểm bản ghi ngoài giao dịch (mô phỏng cạnh tranh mà không cần hai luồng thật).
/// SQLite luôn chạy Serializable nên mức cô lập phải đọc ở đây, không đọc từ CSDL.
/// </summary>
/// <param name="inner">Bộ chạy giao dịch thật.</param>
public sealed class CatalogTransactionProbe(ITransactionExecutor inner) : ITransactionExecutor
{
    /// <summary>Mức cô lập của từng giao dịch đã xin, theo thứ tự.</summary>
    public List<IsolationLevel> Requested { get; } = [];

    /// <summary>Việc chạy MỘT LẦN ngay trước giao dịch đầu tiên (rồi tự xoá) — chỗ để «người khác» commit chen vào.</summary>
    public Action? BeforeTransaction { get; set; }

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Requested.Add(isolationLevel);
        RunBefore();
        return inner.ExecuteInTransactionAsync(action, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        Requested.Add(isolationLevel);
        RunBefore();
        return inner.ExecuteInTransactionAsync(func, isolationLevel, cancellationToken);
    }

    private void RunBefore()
    {
        var action = BeforeTransaction;
        BeforeTransaction = null;
        action?.Invoke();
    }
}

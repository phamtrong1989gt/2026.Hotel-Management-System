using System.Data;
using App.Tests.PMS.HotelScope;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Bộ chạy giao dịch của giàn thử Customer (A-142): ghi lại MỨC CÔ LẬP mỗi giao dịch đã xin (<see cref="CustomerServiceRig.Isolations"/>), chạy MỘT lần việc «trước giao dịch kế tiếp»
/// (<see cref="CustomerServiceRig.BeforeNextTransaction"/> — NGOÀI mọi giao dịch, để «lần gửi song song» commit thật rồi ném bế tắc cho lần đang chạy) và việc «trong giao dịch kế tiếp»
/// (<see cref="CustomerServiceRig.InsideNextTransaction"/> — vd ném <c>FakeDeadlockException</c> 1205). Mỗi móc tự xoá trước khi chạy (lần gọi lồng không gặp lại).
/// </summary>
/// <param name="inner">Bộ chạy giao dịch thật (SQLite).</param>
/// <param name="rig">Giàn thử giữ các móc + danh sách mức cô lập.</param>
/// <param name="db">Context của request (truyền cho móc «trong giao dịch»).</param>
public sealed class CustomerTransactionProbe(ITransactionExecutor inner, CustomerServiceRig rig, ProbeOperationalContext db) : ITransactionExecutor
{
    /// <inheritdoc />
    public async Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        await EnterAsync(isolationLevel);
        await inner.ExecuteInTransactionAsync(() => { TakeInside()?.Invoke(db); return action(); }, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        await EnterAsync(isolationLevel);
        return await inner.ExecuteInTransactionAsync(() => { TakeInside()?.Invoke(db); return func(); }, isolationLevel, cancellationToken);
    }

    /// <summary>Ghi mức cô lập rồi chạy (một lần) móc «trước giao dịch».</summary>
    /// <param name="isolationLevel">Mức cô lập dịch vụ xin.</param>
    private async Task EnterAsync(IsolationLevel isolationLevel)
    {
        rig.Isolations.Add(isolationLevel);
        var before = rig.BeforeNextTransaction;
        rig.BeforeNextTransaction = null;
        if (before != null)
            await before();
    }

    /// <summary>Lấy và xoá móc «trong giao dịch».</summary>
    /// <returns>Móc hoặc null.</returns>
    private Action<ProbeOperationalContext>? TakeInside()
    {
        var inside = rig.InsideNextTransaction;
        rig.InsideNextTransaction = null;
        return inside;
    }
}

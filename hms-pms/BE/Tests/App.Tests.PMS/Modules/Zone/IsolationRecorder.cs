using System.Data;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Bọc <see cref="ITransactionExecutor"/> thật: ghi lại MỨC CÔ LẬP mà nơi gọi xin cho từng giao dịch (theo thứ tự) và chạy <paramref name="onEnter"/> ở ĐẦU thân mỗi giao dịch (bên TRONG giao dịch) —
/// dùng chung cho test Zone / Floor / RoomType / ServiceType (A-140 C3, lessons #26). SQLite nâng mọi mức lên Serializable nên không đọc được từ kết nối; chỉ đọc được từ tham số dịch vụ / bộ chạy lô truyền vào.
/// <paramref name="onEnter"/> là chỗ để «người khác» chèn bản ghi tham chiếu chen vào giữa lúc bắt đầu giao dịch và lúc đếm: phép đếm nằm TRONG giao dịch thì thấy, nằm ở bước kiểm trước giao dịch thì không.
/// </summary>
/// <param name="inner">Bộ chạy giao dịch thật.</param>
/// <param name="levels">Danh sách nhận mức cô lập (giàn thử giữ).</param>
/// <param name="onEnter">Việc chạy ở đầu thân giao dịch (null = không).</param>
public sealed class IsolationRecorder(ITransactionExecutor inner, List<IsolationLevel> levels, Action? onEnter = null) : ITransactionExecutor
{
    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        levels.Add(isolationLevel);
        return inner.ExecuteInTransactionAsync(() => { onEnter?.Invoke(); return action(); }, isolationLevel, cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
    {
        levels.Add(isolationLevel);
        return inner.ExecuteInTransactionAsync(() => { onEnter?.Invoke(); return func(); }, isolationLevel, cancellationToken);
    }
}

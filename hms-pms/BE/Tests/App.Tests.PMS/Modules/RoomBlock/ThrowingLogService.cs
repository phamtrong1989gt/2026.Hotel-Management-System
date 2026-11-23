using PTCore.Application;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// Bộ bọc <see cref="ILogService"/> của test khoá phòng: NÉM lỗi khi nội dung nhật ký thoả <see cref="ThrowWhen"/> (mô phỏng nhật ký hỏng SAU lần lưu đầu của một phòng trong lô), còn lại chuyển cho nhật ký thật.
/// </summary>
public sealed class ThrowingLogService : ILogService
{
    private readonly ILogService _inner;

    /// <summary>Hàm làm gì: bọc nhật ký thật. Tham số: <paramref name="inner"/> — nhật ký thật; <paramref name="throwWhen"/> — điều kiện ném theo nội dung dòng nhật ký.</summary>
    /// <param name="inner">Nhật ký thật.</param>
    /// <param name="throwWhen">Điều kiện ném lỗi theo <c>action</c>.</param>
    public ThrowingLogService(ILogService inner, Func<string, bool> throwWhen)
    {
        _inner = inner;
        ThrowWhen = throwWhen;
    }

    /// <summary>Điều kiện ném lỗi theo nội dung dòng nhật ký.</summary>
    public Func<string, bool> ThrowWhen { get; }

    /// <inheritdoc />
    public Task AddLogAsync(long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
        => Check(action) ?? _inner.AddLogAsync(objectId, action, type, isSuccess);

    /// <inheritdoc />
    public Task AddLogAsync(string objectName, long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
        => Check(action) ?? _inner.AddLogAsync(objectName, objectId, action, type, isSuccess);

    /// <inheritdoc />
    public Task AddLogAsync(string objectName, string objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
        => Check(action) ?? _inner.AddLogAsync(objectName, objectId, action, type, isSuccess);

    private Task? Check(string action)
        => ThrowWhen(action) ? throw new InvalidOperationException("Nhật ký lỗi (thử)") : null;
}

using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// Khoá hàng TX-12 GIẢ (SQLite không khoá hàng — <c>RowLockExtensions</c> chỉ chạy trên SQL Server): ghi lại phòng + thời hạn đã xin; phòng trong <see cref="Busy"/> ⇒ ném <see cref="HousekeepingLockTimeoutException"/> (ERR-BUSY);
/// phòng trong <see cref="Broken"/> ⇒ ném lỗi hạ tầng giả; <see cref="OnLock"/> chạy NGAY SAU khi «giữ khoá» (trong giao dịch của bên gọi) — để chen «người khác vừa sửa» giữa lần quét và lần đọc lại dưới khoá.
/// </summary>
public sealed class ScriptedHousekeepingRowLock : IHousekeepingRowLock
{
    /// <summary>Các phòng «đang bị đóng ngày giữ khoá» ⇒ quá hạn chờ.</summary>
    public HashSet<int> Busy { get; } = [];

    /// <summary>Các phòng mà lần xin khoá ném lỗi bất ngờ (giả lỗi CSDL).</summary>
    public HashSet<int> Broken { get; } = [];

    /// <summary>Việc chạy sau khi «giữ khoá» một phòng (null = không làm gì).</summary>
    public Action<int>? OnLock { get; set; }

    /// <summary>Các lần xin khoá (phòng, thời hạn) theo thứ tự.</summary>
    public List<(int RoomId, TimeSpan Timeout)> Calls { get; } = [];

    /// <inheritdoc />
    public Task<bool> LockRoomAsync(int roomId, TimeSpan timeout, CancellationToken ct = default)
    {
        Calls.Add((roomId, timeout));
        if (Busy.Contains(roomId))
            throw new HousekeepingLockTimeoutException();
        if (Broken.Contains(roomId))
            throw new InvalidOperationException("Lỗi CSDL giả khi khoá phòng " + roomId);
        OnLock?.Invoke(roomId);
        return Task.FromResult(true);
    }
}

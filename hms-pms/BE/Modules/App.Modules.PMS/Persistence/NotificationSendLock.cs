using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá ứng dụng chủ = PHIÊN đã chiếm của khung gửi thông báo (R-14-04-13, R-14-04-40 — module NotificationLog #45): <see cref="DisposeAsync"/> nhả bằng <c>sp_releaseapplock</c> rồi đóng kết nối nếu chính lần chiếm đã mở.
/// Chỉ <see cref="NotificationLogRepository.TryAcquireSendLockAsync"/> dựng lớp này.
/// </summary>
internal sealed class NotificationSendLock : IAsyncDisposable
{
    /// <summary>Câu chiếm khoá: trả mã của <c>sp_getapplock</c> (≥ 0 = được, &lt; 0 = hết thời gian chờ / lỗi).</summary>
    internal const string AcquireSql =
        "DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource = {0}, @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = {1}; SELECT @r AS [Value];";

    private const string ReleaseSql = "EXEC sys.sp_releaseapplock @Resource = {0}, @LockOwner = N'Session';";

    private readonly DatabaseFacade _database;
    private readonly string _resource;
    private readonly bool _closeConnection;
    private int _disposed;

    /// <summary>Hàm làm gì: giữ thông tin để nhả khoá. Tham số: CSDL, tên khoá, có đóng kết nối khi nhả không. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="database">CSDL của DbContext đã chiếm khoá.</param>
    /// <param name="resource">Tên khoá.</param>
    /// <param name="closeConnection">Đóng kết nối khi nhả.</param>
    internal NotificationSendLock(DatabaseFacade database, string resource, bool closeConnection)
    {
        _database = database;
        _resource = resource;
        _closeConnection = closeConnection;
    }

    /// <summary>Hàm làm gì: nhả khoá đúng một lần. Trả về: tác vụ. Tác dụng phụ: một câu SQL, đóng kết nối nếu cần.</summary>
    /// <returns>Tác vụ hoàn tất khi đã nhả.</returns>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
            return;
        try
        {
            await _database.ExecuteSqlRawAsync(ReleaseSql, [_resource], CancellationToken.None);   // hotel-scope-ok: khoá ứng dụng, không chạm dữ liệu
        }
        finally
        {
            if (_closeConnection)
                await _database.CloseConnectionAsync();   // hotel-scope-ok: khoá ứng dụng
        }
    }
}

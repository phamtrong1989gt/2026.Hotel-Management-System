using System.Data.Common;
using System.Globalization;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace App.Modules.PMS.Persistence;

/// <summary>Khoá hàng TX-08 (<see cref="ITimeSystemRowLock"/>; F-11-02 R-11-02-34…36, F-11-03 R-11-03-20): hai câu hằng, mọi câu lọc <c>HotelId</c> của ngữ cảnh khách sạn bằng THAM SỐ (không nối chuỗi). Mẫu <c>ShiftRepository.Locks.cs</c>.</summary>
public partial class TimeSystemRepository : ITimeSystemRowLock
{
    private const int CommandTimeoutMarginSeconds = 30;

    // Đọc thêm một cột NGOÀI chỉ mục và ép đúng chỉ mục: khoá chạm CẢ khoá chỉ mục LẪN dòng gốc. Chỉ đọc [Id] thì khoá nằm riêng ở chỉ mục, lệnh nào đọc thẳng dòng gốc là lọt (K2-2, A-238).
    private const string SystemTimeExclusiveLockSql = "SELECT [Id] AS [Value], [Date] FROM [dbo].[TimeSystem] WITH (XLOCK, HOLDLOCK, ROWLOCK, INDEX([UX_TimeSystem_HotelId])) WHERE [HotelId] = {0}";

    private const string HotelRoomsSharedLockSql = "SELECT [Id] AS [Value], [Status] FROM [dbo].[Room] WITH (HOLDLOCK, INDEX([UX_Room_HotelId_Code])) WHERE [HotelId] = {0}";

    /// <inheritdoc />
    /// <remarks>[Rule] Khoá ĐỘC QUYỀN trước mọi kiểm (R-11-02-34, R-11-03-20). [Side-effect] Chỉ khoá; không đọc ngày.</remarks>
    public async Task<bool> LockSystemTimeExclusiveAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        var rows = await QueryUnderLockAsync(SystemTimeExclusiveLockSql, timeout, ct, hotelId);
        return rows.Count > 0;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Khoá CHIA SẺ <c>Room</c> sau khoá <c>TimeSystem</c> (R-11-02-36). [Side-effect] Chỉ khoá.</remarks>
    public async Task LockHotelRoomsSharedAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        await QueryUnderLockAsync(HotelRoomsSharedLockSql, timeout, ct, hotelId);
    }

    private async ValueTask<int> RequireLockHotelAsync(CancellationToken ct)
    {
        var hotelId = await _lockHotelContext.GetHotelIdAsync(ct);
        if (hotelId is { } value)
            return value;
        var violation = new HotelContextRequiredException();
        _lockHotelContext.RecordViolation(violation);
        throw violation;
    }

    private async Task<List<int>> QueryUnderLockAsync(string sql, TimeSpan timeout, CancellationToken ct, params object[] parameters)
    {
        var database = _context.Database;   // hotel-scope-ok: hai câu khoá hằng TX-08 đều lọc HotelId của ngữ cảnh khách sạn bằng tham số
        if (database.CurrentTransaction is null)
            throw new InvalidOperationException("Khoá ngày hệ thống phải gọi trong giao dịch đang mở.");

        var previousCommandTimeout = database.GetCommandTimeout();
        database.SetCommandTimeout((int)timeout.TotalSeconds + CommandTimeoutMarginSeconds);
        try
        {
            var setTimeout = "SET LOCK_TIMEOUT " + ((long)timeout.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
            await database.ExecuteSqlRawAsync(setTimeout, ct);   // hotel-scope-ok: không chạm dữ liệu
            return await database.SqlQueryRaw<int>(sql, parameters).ToListAsync(ct);   // hotel-scope-ok: câu hằng có [HotelId] = tham số
        }
        catch (SqlException ex) when (StockTransferRepository.IsLockTimeout(ex))
        {
            throw new TimeSystemLockTimeoutException(ex);
        }
        catch (InvalidOperationException ex) when (StockTransferRepository.IsLockTimeout(ex))   // chiến lược thử lại của EF bọc thêm một lớp
        {
            throw new TimeSystemLockTimeoutException(ex);
        }
        finally
        {
            await RestoreAsync(database);
            database.SetCommandTimeout(previousCommandTimeout);
        }
    }

    private static async Task RestoreAsync(DatabaseFacade database)
    {
        try
        {
            await database.ExecuteSqlRawAsync("SET LOCK_TIMEOUT -1", CancellationToken.None);   // hotel-scope-ok: không chạm dữ liệu
        }
        catch (DbException)
        {
            // Phiên / giao dịch đã hỏng: lỗi gốc (nếu có) vẫn nổi lên.
        }
        catch (InvalidOperationException)
        {
            // Kết nối đã đóng hoặc giao dịch đã kết thúc: như trên.
        }
    }
}

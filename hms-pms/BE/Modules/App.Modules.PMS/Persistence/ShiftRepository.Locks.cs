using System.Data.Common;
using System.Globalization;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace App.Modules.PMS.Persistence;

/// <summary>Khoá hàng TX-14 của ca làm việc (<see cref="IShiftRowLock"/>): ba câu hằng, mọi câu đều lọc <c>HotelId</c> của ngữ cảnh khách sạn bằng THAM SỐ (không nối chuỗi).</summary>
public partial class ShiftRepository : IShiftRowLock
{
    private const int CommandTimeoutMarginSeconds = 30;

    private const string SystemTimeLockSql = "SELECT [Id] AS [Value] FROM [dbo].[TimeSystem] WITH (HOLDLOCK, ROWLOCK) WHERE [HotelId] = {0}";

    private const string ShiftLockSql = "SELECT [Id] AS [Value] FROM [dbo].[Shift] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {0} AND [HotelId] = {1}";

    private const string HotelShiftsLockSql = "SELECT [Id] AS [Value] FROM [dbo].[Shift] WITH (XLOCK, HOLDLOCK) WHERE [HotelId] = {0}";

    /// <inheritdoc />
    /// <remarks>[Rule] Khoá chia sẻ TRƯỚC mọi khoá khác (R-10-01-18). [Side-effect] Chỉ khoá; không đọc ngày.</remarks>
    public async Task<bool> LockSystemTimeSharedAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        var rows = await QueryUnderLockAsync(SystemTimeLockSql, timeout, ct, hotelId);
        return rows.Count > 0;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Khoá độc quyền hàng ca (R-10-02-32). [Side-effect] Chỉ khoá.</remarks>
    public async Task<bool> LockShiftAsync(int shiftId, TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        var rows = await QueryUnderLockAsync(ShiftLockSql, timeout, ct, shiftId, hotelId);
        return rows.Count > 0;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Khoá phạm vi mọi ca của khách sạn khi CF-44 bật (R-10-01-11). [Side-effect] Chỉ khoá.</remarks>
    public async Task LockHotelShiftsAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        await QueryUnderLockAsync(HotelShiftsLockSql, timeout, ct, hotelId);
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
        var database = _context.Database;   // hotel-scope-ok: ba câu khoá hằng TX-14 đều lọc HotelId của ngữ cảnh khách sạn bằng tham số
        if (database.CurrentTransaction is null)
            throw new InvalidOperationException("Khoá hàng ca làm việc phải gọi trong giao dịch đang mở.");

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
            throw new ShiftLockTimeoutException(ex);
        }
        catch (InvalidOperationException ex) when (StockTransferRepository.IsLockTimeout(ex))   // chiến lược thử lại của EF bọc thêm một lớp
        {
            throw new ShiftLockTimeoutException(ex);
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

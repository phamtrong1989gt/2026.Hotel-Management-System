using System.Globalization;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Câu khoá hàng phiếu kiểm kê (#39). Cùng cách của <see cref="StockTransferRepository"/> (#40 — lõi chưa có hàm khoá hàng dùng chung, GAP khung đã ghi ở backlog #38): SQL Server tường minh, câu chỉ ĐỌC, có tham số,
/// LUÔN lọc <c>HotelId</c> của ngữ cảnh khách sạn (không nhận từ client); <c>SET LOCK_TIMEOUT</c> chỉ nhận hằng số nên ghép số nguyên do máy chủ tính.
/// </summary>
public partial class StockCountRepository : IStockCountRowLock
{
    /// <summary>Số giây cộng thêm cho thời hạn câu lệnh để thời hạn KHOÁ luôn hết trước.</summary>
    private const int CommandTimeoutMarginSeconds = 30;

    /// <summary>Khoá ĐỘC QUYỀN hàng phiếu: <c>XLOCK</c> + <c>HOLDLOCK</c> giữ khoá X tới hết giao dịch.</summary>
    private const string StockCountLockSql = "SELECT [Id] AS [Value] FROM [dbo].[StockCount] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {0} AND [HotelId] = {1}";

    private readonly IHotelContext _lockHotelContext;

    /// <inheritdoc />
    public async Task<bool> LockStockCountAsync(int stockCountId, TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await _lockHotelContext.GetHotelIdAsync(ct);
        if (hotelId is not { } hotel)
        {
            var violation = new HotelContextRequiredException();
            _lockHotelContext.RecordViolation(violation);
            throw violation;
        }

        var database = _context.Database;   // hotel-scope-ok: câu khoá hàng phiếu lọc HotelId của ngữ cảnh khách sạn bằng tham số
        if (database.CurrentTransaction is null)
            throw new InvalidOperationException("Khoá hàng phiếu kiểm kê phải gọi trong giao dịch đang mở.");

        var previousCommandTimeout = database.GetCommandTimeout();
        database.SetCommandTimeout((int)timeout.TotalSeconds + CommandTimeoutMarginSeconds);
        try
        {
            var setTimeout = "SET LOCK_TIMEOUT " + ((long)timeout.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
            await database.ExecuteSqlRawAsync(setTimeout, ct);   // hotel-scope-ok: không chạm dữ liệu
            var rows = await database.SqlQueryRaw<int>(StockCountLockSql, stockCountId, hotel).ToListAsync(ct);   // hotel-scope-ok: câu hằng có [HotelId] = tham số
            return rows.Count > 0;
        }
        catch (SqlException ex) when (StockTransferRepository.IsLockTimeout(ex))
        {
            throw new StockTransferLockTimeoutException(ex);
        }
        catch (InvalidOperationException ex) when (StockTransferRepository.IsLockTimeout(ex))
        {
            throw new StockTransferLockTimeoutException(ex);
        }
        finally
        {
            try
            {
                await database.ExecuteSqlRawAsync("SET LOCK_TIMEOUT -1", CancellationToken.None);   // hotel-scope-ok: không chạm dữ liệu
            }
            catch (Exception restore) when (restore is System.Data.Common.DbException or InvalidOperationException)
            {
                // Phiên / giao dịch đã hỏng: không còn gì để trả; lỗi gốc (nếu có) vẫn nổi lên.
            }

            database.SetCommandTimeout(previousCommandTimeout);
        }
    }
}

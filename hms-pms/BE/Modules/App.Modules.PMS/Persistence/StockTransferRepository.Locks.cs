using System.Data.Common;
using System.Globalization;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// MỘT chỗ duy nhất của câu khoá hàng TX-28 (F-12-07 R-12-07-17). Lõi KHÔNG có hàm khoá hàng dùng chung (GAP khung) và <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> bị cấm trên repository có phạm vi, nên dùng SQL Server tường minh:
/// câu chỉ ĐỌC, có tham số, LUÔN lọc <c>HotelId</c> của ngữ cảnh khách sạn (không nhận từ client). <c>SET LOCK_TIMEOUT</c> chỉ nhận hằng số nên ghép số nguyên do máy chủ tính (không có đầu vào người dùng trong chữ câu lệnh).
/// </summary>
public partial class StockTransferRepository : IStockTransferRowLock
{
    /// <summary>Mã lỗi SQL Server «Lock request time out period exceeded».</summary>
    private const int SqlLockTimeoutError = 1222;

    /// <summary>Số giây cộng thêm cho thời hạn câu lệnh để thời hạn KHOÁ luôn hết trước (mặc định của SqlClient 30 giây ngắn hơn thời hạn khoá).</summary>
    private const int CommandTimeoutMarginSeconds = 30;

    /// <summary>Khoá CHIA SẺ hàng ngày hệ thống: <c>HOLDLOCK</c> giữ khoá S tới hết giao dịch (kể cả khi CSDL bật READ_COMMITTED_SNAPSHOT).</summary>
    private const string SystemDateLockSql = "SELECT [Date] AS [Value] FROM [dbo].[TimeSystem] WITH (HOLDLOCK, ROWLOCK) WHERE [HotelId] = {0}";

    /// <summary>Khoá ĐỘC QUYỀN hàng sản phẩm: <c>XLOCK</c> + <c>HOLDLOCK</c> giữ khoá X tới hết giao dịch.</summary>
    private const string ProductLockSql = "SELECT [Id] AS [Value] FROM [dbo].[Product] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {0} AND [HotelId] = {1}";

    /// <inheritdoc />
    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        var rows = await QueryUnderLockAsync<DateTime>(SystemDateLockSql, timeout, ct, hotelId);
        return rows.Count == 0 ? null : rows[0];
    }

    /// <inheritdoc />
    public async Task<bool> LockProductAsync(int productId, TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        var rows = await QueryUnderLockAsync<int>(ProductLockSql, timeout, ct, productId, hotelId);
        return rows.Count > 0;
    }

    /// <summary>Khách sạn của request cho câu khoá; ngữ cảnh rỗng ⇒ ghi vi phạm (để bộ lọc trả 400) rồi ném — fail-closed như lớp nền có phạm vi.</summary>
    private async ValueTask<int> RequireLockHotelAsync(CancellationToken ct)
    {
        var hotelId = await _lockHotelContext.GetHotelIdAsync(ct);
        if (hotelId is { } value)
            return value;
        var violation = new HotelContextRequiredException();
        _lockHotelContext.RecordViolation(violation);
        throw violation;
    }

    /// <summary>
    /// Hàm làm gì: chạy MỘT câu khoá trong giao dịch đang mở với <c>LOCK_TIMEOUT</c> = <paramref name="timeout"/>, rồi LUÔN (kể cả khi lỗi hoặc bị huỷ) trả <c>LOCK_TIMEOUT</c> và thời hạn câu lệnh về như cũ. Lỗi 1222 ⇒ <see cref="StockTransferLockTimeoutException"/>.
    /// Không có giao dịch ⇒ ném (khoá sẽ nhả ngay, vô nghĩa — fail-closed).
    /// </summary>
    private async Task<List<T>> QueryUnderLockAsync<T>(string sql, TimeSpan timeout, CancellationToken ct, params object[] parameters)
    {
        var database = _context.Database;   // hotel-scope-ok: câu khoá hàng TX-28 lọc HotelId của ngữ cảnh khách sạn bằng tham số
        if (database.CurrentTransaction is null)
            throw new InvalidOperationException("Khoá hàng chuyển kho phải gọi trong giao dịch đang mở.");

        var previousCommandTimeout = database.GetCommandTimeout();
        database.SetCommandTimeout((int)timeout.TotalSeconds + CommandTimeoutMarginSeconds);
        try
        {
            var setTimeout = "SET LOCK_TIMEOUT " + ((long)timeout.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
            await database.ExecuteSqlRawAsync(setTimeout, ct);   // hotel-scope-ok: không chạm dữ liệu
            return await database.SqlQueryRaw<T>(sql, parameters).ToListAsync(ct);   // hotel-scope-ok: hai câu hằng ở trên đều có [HotelId] = tham số
        }
        catch (SqlException ex) when (IsLockTimeout(ex))
        {
            throw new StockTransferLockTimeoutException(ex);
        }
        catch (InvalidOperationException ex) when (IsLockTimeout(ex))   // chiến lược thử lại của EF bọc thêm một lớp
        {
            throw new StockTransferLockTimeoutException(ex);
        }
        finally
        {
            await RestoreLockTimeoutAsync(database);
            database.SetCommandTimeout(previousCommandTimeout);
        }
    }

    /// <summary>
    /// Trả <c>LOCK_TIMEOUT</c> của phiên về mặc định. KHÔNG dùng token của yêu cầu (đã huỷ thì vẫn phải trả); lỗi khi trả (giao dịch / kết nối đã hỏng) được BỎ QUA để không che lỗi gốc — kết nối hỏng về bể được đặt lại.
    /// </summary>
    private static async Task RestoreLockTimeoutAsync(DatabaseFacade database)
    {
        try
        {
            await database.ExecuteSqlRawAsync("SET LOCK_TIMEOUT -1", CancellationToken.None);   // hotel-scope-ok: không chạm dữ liệu
        }
        catch (DbException)
        {
            // Phiên / giao dịch đã hỏng: không còn gì để trả; lỗi gốc (nếu có) vẫn nổi lên.
        }
        catch (InvalidOperationException)
        {
            // Kết nối đã đóng hoặc giao dịch đã kết thúc: như trên.
        }
    }

    /// <summary>
    /// Hàm làm gì: nhận lỗi «chờ khoá quá hạn» của SQL Server (1222) ở bất kỳ tầng nào của chuỗi ngoại lệ (chiến lược thử lại của EF có thể bọc thêm một lớp). Tham số: <paramref name="error"/>.
    /// Trả về: <c>true</c> khi là 1222. Tác dụng phụ: không.
    /// </summary>
    /// <param name="error">Ngoại lệ bắt được.</param>
    /// <returns>Có phải quá hạn khoá.</returns>
    public static bool IsLockTimeout(Exception? error)
    {
        for (var current = error; current is not null; current = current.InnerException)
            if (current is SqlException { Number: SqlLockTimeoutError })
                return true;
        return false;
    }
}

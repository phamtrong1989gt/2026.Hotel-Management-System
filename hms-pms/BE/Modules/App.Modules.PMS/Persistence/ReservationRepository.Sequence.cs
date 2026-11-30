using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>Bộ cấp số thứ tự <c>BookingReference</c> (<see cref="IBookingReferenceSequence"/>) của <see cref="ReservationRepository"/>.</summary>
public partial class ReservationRepository : IBookingReferenceSequence
{
    /// <summary>Khoá ứng dụng theo năm, chủ = giao dịch; không lấy được trong hạn ⇒ ném lỗi 51222 (đổi thành <c>ERR-BUSY</c>).</summary>
    private const string SequenceLockSql =
        "DECLARE @lock int; EXEC @lock = sp_getapplock @Resource = {0}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = {1}; "
        + "IF @lock < 0 THROW 51222, 'BookingReference lock timeout', 1;";

    /// <summary>MAX phần số của mã cùng năm ở MỌI khách sạn (chỉ đọc một số).</summary>
    private const string SequenceMaxSql =
        "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING([BookingReference], {0}, 20) AS int)), 0) AS [Value] FROM [dbo].[Reservation] WHERE [BookingReference] LIKE {1}";

    private const int SequenceLockTimeoutError = 51222;

    /// <inheritdoc />
    public async Task<int> NextAsync(int year, TimeSpan timeout, CancellationToken ct = default)
    {
        var database = _context.Database;   // hotel-scope-ok: số thứ tự là TOÀN hệ thống (BR-M06-028) — câu chỉ đọc MAX phần số của mã, không trả dòng đơn nào
        var prefix = "BK-" + year.ToString("D4", CultureInfo.InvariantCulture) + "-";
        await TakeApplockAsync($"PMS:BookingReference:{year}", timeout, ct);
        try
        {
            var rows = await database.SqlQueryRaw<int>(SequenceMaxSql, prefix.Length + 1, prefix + "%").ToListAsync(ct);   // hotel-scope-ok: xem trên
            return (rows.Count == 0 ? 0 : rows[0]) + 1;
        }
        catch (Exception ex) when (IsSequenceLockTimeout(ex))
        {
            throw new ReservationLockTimeoutException(ex);
        }
    }

    /// <summary>Khoá ứng dụng độc quyền, chủ = giao dịch (giữ tới commit); quá hạn chờ — kể cả hết thời gian chờ phía máy khách (SqlException -2) — ⇒ <see cref="ReservationLockTimeoutException"/>.</summary>
    private async Task TakeApplockAsync(string resource, TimeSpan timeout, CancellationToken ct)
    {
        var database = _context.Database;   // hotel-scope-ok: khoá ứng dụng, không chạm dữ liệu
        if (database.CurrentTransaction is null)
            throw new InvalidOperationException("Khoá ứng dụng của đơn đặt phòng phải lấy trong giao dịch đang mở.");
        try
        {
            await database.ExecuteSqlRawAsync(SequenceLockSql, [resource, (int)Math.Ceiling(timeout.TotalMilliseconds)], ct);   // hotel-scope-ok: xem trên
        }
        catch (Exception ex) when (IsSequenceLockTimeout(ex))
        {
            throw new ReservationLockTimeoutException(ex);
        }
    }

    private static bool IsSequenceLockTimeout(Exception? error)
    {
        for (var current = error; current is not null; current = current.InnerException)
            if (current is SqlException { Number: SequenceLockTimeoutError or 1222 or -2 })
                return true;
        return false;
    }
}

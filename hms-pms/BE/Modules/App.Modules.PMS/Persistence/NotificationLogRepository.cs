using System.Data;
using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="INotificationLogRepository"/> trên database Operational (<see cref="HotelScopedRepository{T, TRepo}"/> — H1; mặc định đóng ghi hẹp khách sạn mới). MOD-14 bổ sung truy vấn khi sinh (không ghi đè phần đã có).
/// </summary>
public class NotificationLogRepository : HotelScopedRepository<NotificationLog, INotificationLogRepository>, INotificationLogRepository
{
    /// <summary>Hàm làm gì: khởi tạo repository trên context Operational. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public NotificationLogRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountByTemplateAsync(IReadOnlyCollection<int> templateIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(templateIds);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(x => x.TemplateId != null && templateIds.Contains(x.TemplateId.Value)).CountByKeyAsync(x => x.TemplateId!.Value, ct);
    }

    /// <inheritdoc />
    public async Task<Dictionary<byte, int>> CountByStatusAsync(Expression<Func<NotificationLog, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.Status, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-14-04-13: khoá chủ = PHIÊN (KHÔNG giữ giao dịch khi gọi mạng); khoá chạy, không phải dòng nhật ký. Tên khoá do dịch vụ dựng có HotelId nên không chạm khách sạn khác.</remarks>
    public async Task<IAsyncDisposable?> TryAcquireSendLockAsync(string resource, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        var database = _context.Database;   // hotel-scope-ok: khoá ứng dụng, không chạm dữ liệu
        var opened = database.GetDbConnection().State != ConnectionState.Open;   // hotel-scope-ok: xem trên
        if (opened)
            await database.OpenConnectionAsync(ct);   // hotel-scope-ok: xem trên
        try
        {
            var ms = (int)Math.Max(0, Math.Ceiling(timeout.TotalMilliseconds));
            var rows = await database.SqlQueryRaw<int>(NotificationSendLock.AcquireSql, resource, ms).ToListAsync(ct);   // hotel-scope-ok: xem trên
            if (rows.Count > 0 && rows[0] >= 0)
                return new NotificationSendLock(database, resource, opened);
        }
        catch
        {
            if (opened)
                await database.CloseConnectionAsync();   // hotel-scope-ok: xem trên
            throw;
        }

        if (opened)
            await database.CloseConnectionAsync();   // hotel-scope-ok: xem trên
        return null;
    }
}

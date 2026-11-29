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
}

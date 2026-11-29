using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="INotificationRuleRepository"/> trên database Operational (<see cref="HotelScopedRepository{T, TRepo}"/> — H1; mặc định đóng ghi hẹp khách sạn mới).
/// </summary>
public class NotificationRuleRepository : HotelScopedRepository<NotificationRule, INotificationRuleRepository>, INotificationRuleRepository
{
    /// <inheritdoc />
    /// <remarks>[Rule] Bên nhận EV-18 <c>HotelDefaultsHotelCreatedHandler</c> nạp bộ danh mục chuẩn cho khách sạn MỚI trong giao dịch K77 — mặc định đóng ở lớp nền, mở riêng ở đây (H1b, A-107; gate HotelScopeArchitectureTests ràng theo cặp người gọi → đích).</remarks>
    protected override bool AllowNewHotelWrites => true;

    /// <summary>Hàm làm gì: khởi tạo repository trên context Operational. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public NotificationRuleRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountByTemplateAsync(IReadOnlyCollection<int> templateIds, bool activeOnly, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(templateIds);
        var query = await ScopedQueryAsync(ct);
        var rules = query.AsNoTracking().Where(x => x.TemplateId != null && templateIds.Contains(x.TemplateId.Value));
        if (activeOnly)
            rules = rules.Where(x => x.IsActive);
        return await rules.CountByKeyAsync(x => x.TemplateId!.Value, ct);
    }

    /// <inheritdoc />
    public async Task<Dictionary<bool, int>> CountByIsActiveAsync(Expression<Func<NotificationRule, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.IsActive, ct);
    }
}

using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="INotificationTemplateRepository"/> trên database Operational (<see cref="HotelScopedRepository{T, TRepo}"/> — H1; ghi hẹp khách sạn mới MỞ riêng ở đây: khách sạn mới được nạp sẵn bộ mẫu chuẩn qua EV-18, A-107 — thay câu cũ «khách sạn mới chưa tự có mẫu» của A-101).
/// </summary>
public class NotificationTemplateRepository : HotelScopedRepository<NotificationTemplate, INotificationTemplateRepository>, INotificationTemplateRepository
{
    /// <inheritdoc />
    /// <remarks>[Rule] Bên nhận EV-18 <c>HotelDefaultsHotelCreatedHandler</c> nạp bộ danh mục chuẩn cho khách sạn MỚI trong giao dịch K77 — mặc định đóng ở lớp nền, mở riêng ở đây (H1b, A-107; gate HotelScopeArchitectureTests ràng theo cặp người gọi → đích).</remarks>
    protected override bool AllowNewHotelWrites => true;

    /// <summary>Hàm làm gì: khởi tạo repository trên context Operational. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public NotificationTemplateRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<Dictionary<bool, int>> CountByIsActiveAsync(Expression<Func<NotificationTemplate, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.IsActive, ct);
    }
}

using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="NotificationTemplate"/> (MOD-14 · F-14-01). Entity THEO KHÁCH SẠN: hàm chuẩn đã lọc theo khách sạn của request, bản ghi khách sạn khác ⇒ 403 ở hàm theo Id (H1, R-14-01-1). #43 / #45 dùng lại.
/// </summary>
public interface INotificationTemplateRepository : IEntityBaseRepository<NotificationTemplate>, IRoutedRepository<INotificationTemplateRepository>, ICrossHotelWriteRepository<NotificationTemplate>
{
    /// <summary>Đếm mẫu của khách sạn đang mở theo cờ Hoạt động (hàng chip — một truy vấn gom).</summary>
    /// <param name="predicate">Điều kiện lọc (không gồm cột chip).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cờ → số dòng (nhóm trống không có khoá).</returns>
    Task<Dictionary<bool, int>> CountByIsActiveAsync(Expression<Func<NotificationTemplate, bool>> predicate, CancellationToken ct = default);
}

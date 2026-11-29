using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="NotificationRule"/> — bảng của MOD-14 (#43 sở hữu); module Mẫu thông báo (#42) CHỈ ĐỌC để đếm quy tắc trỏ tới mẫu (R-14-01-13, R-14-01-14, R-14-01-37, DC-12; luật B1–B2).
/// Entity THEO KHÁCH SẠN (hàm chuẩn đã lọc theo khách sạn của request). #43 bổ sung truy vấn khi sinh (không ghi đè phần đã có).
/// </summary>
public interface INotificationRuleRepository : IEntityBaseRepository<NotificationRule>, IRoutedRepository<INotificationRuleRepository>, ICrossHotelWriteRepository<NotificationRule>
{
    /// <summary>Đếm quy tắc của khách sạn đang mở trỏ tới từng mẫu — MỘT truy vấn gom (IX_NotificationRule_TemplateId).</summary>
    /// <param name="templateIds">Id mẫu.</param>
    /// <param name="activeOnly">true = chỉ quy tắc đang hoạt động (cảnh báo tắt mẫu, R-14-01-13); false = mọi quy tắc (chặn xoá, R-14-01-14).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id mẫu → số quy tắc (mẫu không có quy tắc không có khoá).</returns>
    Task<Dictionary<int, int>> CountByTemplateAsync(IReadOnlyCollection<int> templateIds, bool activeOnly, CancellationToken ct = default);

    /// <summary>Đếm quy tắc của khách sạn đang mở theo cờ Hoạt động (hàng chip — một truy vấn gom; module #43).</summary>
    /// <param name="predicate">Điều kiện lọc (không gồm cột chip).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cờ → số dòng (nhóm trống không có khoá).</returns>
    Task<Dictionary<bool, int>> CountByIsActiveAsync(Expression<Func<NotificationRule, bool>> predicate, CancellationToken ct = default);
}

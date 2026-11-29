using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="NotificationLog"/> — bảng của MOD-14; ở module Customer (#20) CHỈ ĐỌC để đếm <c>CustomerId</c> (R-03-03-36, DC-12; luật B1–B2). Entity THEO KHÁCH SẠN (hàm chuẩn đã lọc theo khách sạn của request).
/// </summary>
public interface INotificationLogRepository : IEntityBaseRepository<NotificationLog>, IRoutedRepository<INotificationLogRepository>
{
    /// <summary>Đếm dòng nhật ký gửi của khách sạn đang mở theo mẫu đã dùng — MỘT truy vấn gom (IX_NotificationLog_TemplateId); module Mẫu thông báo (#42) dùng để chặn xoá (R-14-01-14).</summary>
    /// <param name="templateIds">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id mẫu → số dòng (mẫu không có dòng không có khoá).</returns>
    Task<Dictionary<int, int>> CountByTemplateAsync(IReadOnlyCollection<int> templateIds, CancellationToken ct = default);
}

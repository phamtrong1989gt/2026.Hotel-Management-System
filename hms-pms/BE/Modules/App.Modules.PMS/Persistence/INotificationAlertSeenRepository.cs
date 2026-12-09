using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="NotificationAlertSeen"/> — mốc đã xem cảnh báo theo người dùng (F-14-06); entity THEO KHÁCH SẠN (mọi hàm chuẩn đã lọc theo khách sạn của request — H1).</summary>
public interface INotificationAlertSeenRepository : IEntityBaseRepository<NotificationAlertSeen>, IRoutedRepository<INotificationAlertSeenRepository>
{
}

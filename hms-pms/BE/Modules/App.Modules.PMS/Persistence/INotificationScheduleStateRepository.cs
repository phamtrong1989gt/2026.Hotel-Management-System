using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="NotificationScheduleState"/> — trạng thái quét (F-14-05); entity THEO KHÁCH SẠN (mọi hàm chuẩn đã lọc theo khách sạn của request — H1).</summary>
public interface INotificationScheduleStateRepository : IEntityBaseRepository<NotificationScheduleState>, IRoutedRepository<INotificationScheduleStateRepository>
{
}

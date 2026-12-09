using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="NotificationBatchItem"/> — vùng đệm lô (F-14-02; #45 chỉ dọn); entity THEO KHÁCH SẠN (mọi hàm chuẩn đã lọc theo khách sạn của request — H1).</summary>
public interface INotificationBatchItemRepository : IEntityBaseRepository<NotificationBatchItem>, IRoutedRepository<INotificationBatchItemRepository>
{
}

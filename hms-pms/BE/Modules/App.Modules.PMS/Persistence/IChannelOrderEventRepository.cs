using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Lịch sử xử lý đơn kênh (chỉ thêm) — chỉ trong khách sạn của request.</summary>
public interface IChannelOrderEventRepository : IEntityBaseRepository<ChannelOrderEvent>, IRoutedRepository<IChannelOrderEventRepository>
{
}

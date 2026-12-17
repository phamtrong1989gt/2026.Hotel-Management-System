using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Hàng đợi thay đổi đi lên kênh bán (MOD-16) — chỉ trong khách sạn của request.</summary>
public interface IChannelChangeRepository : IEntityBaseRepository<ChannelChange>, IRoutedRepository<IChannelChangeRepository>
{
}

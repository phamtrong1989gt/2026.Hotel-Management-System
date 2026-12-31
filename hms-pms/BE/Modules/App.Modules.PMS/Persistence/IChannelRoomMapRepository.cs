using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Ghép loại phòng với kênh bán — chỉ trong khách sạn của request.</summary>
public interface IChannelRoomMapRepository : IEntityBaseRepository<ChannelRoomMap>, IRoutedRepository<IChannelRoomMapRepository>
{
    /// <summary>«RoomTypeId → số dòng ghép» (DC-12, R-16-02-9).</summary>
    Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default);
}

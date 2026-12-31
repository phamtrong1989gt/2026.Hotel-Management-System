using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Tình trạng chạy của kết nối kênh bán — chỉ trong khách sạn của request. Nơi ghi: <c>IChannelConnectionStateStore</c>.</summary>
public interface IChannelConnectionStateRepository : IEntityBaseRepository<ChannelConnectionState>, IRoutedRepository<IChannelConnectionStateRepository>
{
    /// <summary>Gỡ theo dõi một dòng (lưu hỏng thì phải gỡ để không kéo theo lần lưu sau của cùng scope).</summary>
    void Forget(ChannelConnectionState entity);
}

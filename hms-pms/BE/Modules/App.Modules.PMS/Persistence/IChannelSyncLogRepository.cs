using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Nhật ký gọi Hotel Link (chỉ thêm) — chỉ trong khách sạn của request.</summary>
public interface IChannelSyncLogRepository : IEntityBaseRepository<ChannelSyncLog>, IRoutedRepository<IChannelSyncLogRepository>
{
    /// <summary>Gỡ theo dõi dòng lưu hỏng để không kéo theo lần lưu sau của cùng scope.</summary>
    void Forget(ChannelSyncLog entity);

    /// <summary>Id những người đã có dòng nhật ký (0 = tự động).</summary>
    Task<List<int>> GetActorIdsAsync(CancellationToken ct = default);
}

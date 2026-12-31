using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Hộp thư đơn kênh — chỉ trong khách sạn của request.</summary>
public interface IChannelOrderRepository : IEntityBaseRepository<ChannelOrder>, IRoutedRepository<IChannelOrderRepository>
{
    /// <summary>Một trang của danh sách (R-16-07-20): «Cần xử lý» và «Lỗi» trước, rồi theo <c>ReceivedAt</c> giảm dần.</summary>
    Task<(List<ChannelOrder> Items, int Total)> PageAsync(ChannelOrderSearchFilter filter, int pageIndex, int pageSize, CancellationToken ct = default);

    /// <summary>Số đơn theo trạng thái với cùng bộ lọc (trừ lọc trạng thái).</summary>
    Task<Dictionary<EChannelOrderStatus, int>> CountByStatusAsync(ChannelOrderSearchFilter filter, CancellationToken ct = default);

    /// <summary>
    /// Bỏ theo dõi MỌI thực thể của DbContext trong scope: gọi quanh lệnh đặt phòng — giao dịch đặt phòng dùng chung DbContext, thực thể còn theo dõi (hỏng / cũ) sẽ bị ghi kèm hoặc đọc lại bản cũ.
    /// </summary>
    /// <summary>Các nguồn đã từng gửi đơn của khách sạn (ô lọc «Nguồn»).</summary>
    Task<List<string>> SourcesAsync(CancellationToken ct = default);

    void ResetTracking();
}

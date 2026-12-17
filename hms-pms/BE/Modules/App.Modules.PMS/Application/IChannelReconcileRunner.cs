using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Xếp lượt đối soát của khách sạn đang làm việc vào hàng đợi đẩy kênh bán.</summary>
public interface IChannelReconcileRunner
{
    /// <summary>
    /// Mỗi mức trong <paramref name="tiers"/> ghi một dòng <see cref="ChannelChange"/> cho MỖI loại phòng. Đã có dòng Pending phủ trọn khoảng đó ⇒ không ghi thêm.
    /// </summary>
    /// <param name="tiers">Các mức đã tới hạn.</param>
    /// <param name="pushDays">«Số ngày đẩy trước».</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số dòng đã ghi.</returns>
    Task<int> EnqueueAsync(IReadOnlyList<ChannelReconcileTier> tiers, int pushDays, CancellationToken ct = default);
}

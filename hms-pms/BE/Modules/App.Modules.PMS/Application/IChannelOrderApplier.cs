using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Áp đơn trong hộp thư vào đặt phòng qua <see cref="IChannelReservationGateway"/> (F-16-07). Khách sạn của request.</summary>
public interface IChannelOrderApplier
{
    /// <summary>Áp mọi đơn «Chờ áp» tới hạn, theo thứ tự nhận; chỉ khi đang Chạy thật. Một đơn hỏng không ảnh hưởng đơn khác.</summary>
    Task ApplyDueAsync(Func<CancellationToken, Task>? heartbeat, CancellationToken ct = default);

    /// <summary>
    /// Nhận (giữ) một đơn đang ở một trong <paramref name="from"/>; <c>false</c> = đã có người khác nhận (R-16-07-18). Đơn được đưa về «Chờ áp» với hạn giữ.
    /// </summary>
    Task<bool> ClaimAsync(int orderId, IReadOnlyCollection<EChannelOrderStatus> from, int userId, bool resetAttempts, CancellationToken ct = default);

    /// <summary>Áp một đơn ĐÃ giữ. <paramref name="overbookReason"/> = «Áp dù hết phòng».</summary>
    Task<ChannelOrderApplyResult> ApplyClaimedAsync(int orderId, int userId, string? overbookReason, CancellationToken ct = default);
}

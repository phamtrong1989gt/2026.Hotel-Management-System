namespace App.Modules.PMS.Application;

/// <summary>Một nhịp đẩy tự động của khách sạn đang mở (F-16-04).</summary>
public interface IChannelAutoPush
{
    /// <param name="now">Bây giờ (giờ thật).</param>
    /// <param name="pullFailingSince">Mốc bắt đầu không nhận được đơn (<c>null</c> = đang bình thường).</param>
    /// <param name="ct">Token huỷ.</param>
    Task<ChannelAutoPushResult> RunAsync(DateTime now, DateTime? pullFailingSince, CancellationToken ct = default);
}

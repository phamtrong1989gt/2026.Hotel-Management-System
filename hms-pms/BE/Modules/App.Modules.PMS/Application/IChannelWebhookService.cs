namespace App.Modules.PMS.Application;

public interface IChannelWebhookService
{
    /// <summary>
    /// Webhook chỉ xin kéo ngay (R-16-06-2): mã đúng và khách sạn đang bật thì đặt <c>PullRequestedAt</c>. KHÔNG trả gì về việc mã đúng hay sai; không ghi mã vào log.
    /// </summary>
    Task SignalAsync(string? key, CancellationToken ct = default);
}

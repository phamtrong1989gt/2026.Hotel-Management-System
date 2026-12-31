using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelWebhookService"/>. Lời gọi ẨN DANH nên không có ngữ cảnh khách sạn: tra mã bằng truy vấn XUYÊN KHÁCH SẠN có chủ đích
/// (<see cref="IChannelWebhookLookup"/>) rồi đặt «xin kéo ngay» TRONG phạm vi khách sạn đó (<see cref="ChannelHotelScope"/>).
/// </summary>
public sealed class ChannelWebhookService : IChannelWebhookService
{
    private readonly ILogger<ChannelWebhookService> _logger;
    private readonly IChannelWebhookLookup _lookup;
    private readonly ChannelHotelScope _hotelScope;

    public ChannelWebhookService(ILogger<ChannelWebhookService> logger, IChannelWebhookLookup lookup, ChannelHotelScope hotelScope)
    {
        _logger = logger;
        _lookup = lookup;
        _hotelScope = hotelScope;
    }

    public async Task SignalAsync(string? key, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > ChannelConnection.WebhookKeyMaxLength)
            return;
        try
        {
            if (await _lookup.FindAsync(key, ct) is not { } target)
                return;
            var done = await _hotelScope.RunAsync(target.HotelId, target.DepartmentId,
                (services, token) => services.GetRequiredService<IChannelConnectionStateStore>().RequestPullAsync(token), ct);
            if (!done)
                _logger.LogWarning("Webhook Hotel Link: khách sạn #{HotelId} — tài khoản chạy job chưa cấu hình hoặc không giữ vai trò, không đặt được yêu cầu kéo", target.HotelId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Không ghi ex: câu lỗi của CSDL có thể chứa mã bí mật (R-16-06-3). Lịch kéo mỗi phút vẫn là đường chính.
            _logger.LogWarning("Webhook Hotel Link: không ghi được yêu cầu kéo ({Error})", ex.GetType().Name);
        }
    }
}

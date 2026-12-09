using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chạy việc của bên nhận sự kiện MOD-14 trong SCOPE DI RIÊNG (DbContext riêng) — DEV CHỐT 1: bên nhận KHÔNG BAO GIỜ ném ra nơi phát và KHÔNG được lưu lại thay đổi đang treo của nơi phát
/// (EV-23 phát SAU rollback trong cùng scope — PRD §9.4). Scope con dùng cùng HttpContext ⇒ cùng khách sạn của request (H1); khách sạn của phong bì khác khách sạn đang chạy ⇒ bỏ qua, ghi log.
/// </summary>
public sealed class NotificationEventScope
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<NotificationEventScope> _logger;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: nhà máy scope, log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="scopes">Nhà máy scope DI.</param>
    /// <param name="logger">Log máy chủ.</param>
    public NotificationEventScope(IServiceScopeFactory scopes, ILogger<NotificationEventScope> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    /// <summary>
    /// Hàm làm gì: chạy <paramref name="work"/> trong scope mới, bắt MỌI lỗi. Tham số: tên sự kiện, khách sạn của phong bì, việc, token huỷ. Trả về: tác vụ (không bao giờ lỗi). Tác dụng phụ: theo việc; lỗi ⇒ log Error.
    /// </summary>
    /// <param name="eventName">Tên sự kiện (log).</param>
    /// <param name="hotelId">Khách sạn của phong bì.</param>
    /// <param name="work">Việc cần chạy với service provider của scope mới.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tác vụ.</returns>
    public async Task RunAsync(string eventName, int hotelId, Func<IServiceProvider, CancellationToken, Task> work, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(work);
        try
        {
            if (hotelId <= 0)
            {
                _logger.LogError("MOD-14 nhận {Event} thiếu HotelId — bỏ qua, không ghi nhật ký gửi (ENVELOPE_INVALID)", eventName);
                return;
            }

            using var scope = _scopes.CreateScope();
            var current = await scope.ServiceProvider.GetRequiredService<IHotelContext>().GetHotelIdAsync(ct);
            if (current != hotelId)
            {
                _logger.LogError("MOD-14 nhận {Event} của khách sạn #{EventHotel} khi ngữ cảnh là #{CurrentHotel} — bỏ qua (H1)", eventName, hotelId, current);
                return;
            }

            await work(scope.ServiceProvider, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MOD-14 xử lý {Event} lỗi — đã nuốt lỗi, KHÔNG ảnh hưởng nơi phát (A-55 chưa có hộp sự kiện để giao lại)", eventName);
        }
    }
}

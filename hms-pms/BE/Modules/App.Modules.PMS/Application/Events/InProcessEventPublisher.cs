using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// Bản cài <see cref="IEventPublisher"/> hiện hành (H3, dev chốt 2026-11-26 — F-11-01 R-11-01-4): gọi MỌI <see cref="IEventHandler{TEvent}"/> đã đăng ký DI, TUẦN TỰ theo thứ tự đăng ký, ĐỒNG BỘ, trong chính scope (nên cùng <c>DbContext</c> và giao dịch đang mở) của nơi phát.
/// Chưa outbox (A-55 chờ lõi), không <c>EventId</c>, không hộp nhận (R-11-01-11). Sự kiện chưa có bên nhận ⇒ chỉ ghi log, không làm gì khác. KHÔNG bắt lỗi: bên nhận ném thì lỗi nổi ra nơi phát để giao dịch rollback.
/// Mẫu thông điệp TĨNH (R70); KHÔNG ghi nội dung sự kiện (bản tổng quát có thể mang dữ liệu nhạy cảm về sau).
/// </summary>
public sealed class InProcessEventPublisher : IEventPublisher
{
    private readonly IServiceProvider _services;
    private readonly ILogger<InProcessEventPublisher> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ phát. Tham số: <paramref name="services"/> — bộ cấp dịch vụ CỦA SCOPE hiện tại (đăng ký bộ phát phải là scoped / transient để bên nhận dùng chung DbContext của request); <paramref name="logger"/> — log kỹ thuật.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="services">Bộ cấp dịch vụ của scope.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public InProcessEventPublisher(IServiceProvider services, ILogger<InProcessEventPublisher> logger)
    {
        _services = services;
        _logger = logger;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Bên nhận tìm theo kiểu KHAI BÁO <typeparamref name="TEvent"/> — nơi phát truyền đúng kiểu sự kiện cụ thể (không truyền qua biến kiểu cha). Bên nhận ném ⇒ các bên đứng sau KHÔNG được gọi.
    /// [Side-effect] Một dòng log mức Information rồi tác dụng phụ của từng bên nhận.
    /// </remarks>
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(@event);
        var handlers = _services.GetServices<IEventHandler<TEvent>>().ToList();
        _logger.LogInformation("Phát sự kiện {EventType} tới {HandlerCount} bên nhận (đồng bộ, chưa outbox)", typeof(TEvent).Name, handlers.Count);

        foreach (var handler in handlers)
        {
            ct.ThrowIfCancellationRequested();
            await handler.HandleAsync(@event, ct);
        }
    }
}

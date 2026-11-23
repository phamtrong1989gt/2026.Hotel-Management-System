using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// Bản ĐẦU của <see cref="IEventPublisher"/> (H3 tối thiểu): CHỈ ghi log kỹ thuật tên kiểu sự kiện, chưa outbox (A-55 chờ lõi), chưa gọi <see cref="IEventHandler{TEvent}"/> nào — nên phát EV-18 không thể làm hỏng giao dịch K77 (PRD Hotel 9.3).
/// Mẫu thông điệp TĨNH (R70); KHÔNG ghi nội dung sự kiện (bản tổng quát có thể mang dữ liệu nhạy cảm về sau).
/// </summary>
public sealed class LoggingEventPublisher : IEventPublisher
{
    private readonly ILogger<LoggingEventPublisher> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ phát. Tham số: <paramref name="logger"/> — log kỹ thuật. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    public LoggingEventPublisher(ILogger<LoggingEventPublisher> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Không ném, không nhận bên nào. [Side-effect] Một dòng log mức Information.</remarks>
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        _logger.LogInformation("Phát sự kiện {EventType} (bản đầu H3 chỉ ghi log, chưa outbox, chưa có bên nhận)", typeof(TEvent).Name);
        return Task.CompletedTask;
    }
}

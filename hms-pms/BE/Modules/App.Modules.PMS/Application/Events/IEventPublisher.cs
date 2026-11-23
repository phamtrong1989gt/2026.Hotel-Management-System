namespace App.Modules.PMS.Application.Events;

/// <summary>
/// H3 tối thiểu (D-04 — giao diện sự kiện nằm trong Main; A-55 outbox dùng chung CHỜ lõi): cửa PHÁT sự kiện giữa các module. Bản đầu <see cref="LoggingEventPublisher"/> CHỈ GHI LOG, chưa outbox / chưa gọi <see cref="IEventHandler{TEvent}"/> nào;
/// không bảng <c>EventOutbox</c> / <c>EventInbox</c> (R-02-01-34). K77 phát EV-18 (<see cref="HotelCreatedEvent"/>) qua giao diện này TRONG cùng giao dịch, SAU khi ghi bản ghi con và TRƯỚC commit (R-02-01-33).
/// Chữ ký ĐỀ XUẤT của spec [AI-PROPOSED] — đổi sang outbox của lõi khi A-55 xong không đổi chỗ gọi.
/// </summary>
public interface IEventPublisher
{
    /// <summary>
    /// Hàm làm gì: phát một sự kiện. Tham số: <paramref name="event"/> — nội dung sự kiện; <paramref name="ct"/> — token huỷ. Trả về: tác vụ hoàn tất khi đã ghi nhận phát. Tác dụng phụ: tuỳ bản cài (bản đầu chỉ ghi log).
    /// Bản cài ĐỒNG BỘ trong giao dịch có thể ném để làm hỏng giao dịch (MOD-11 từ chối EV-18 — R-02-01-30); bản đầu KHÔNG ném.
    /// </summary>
    /// <typeparam name="TEvent">Kiểu sự kiện.</typeparam>
    /// <param name="event">Sự kiện cần phát.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi đã phát.</returns>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class;
}

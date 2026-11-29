namespace App.Modules.PMS.Application.Events;

/// <summary>
/// H3 tối thiểu (D-04 — giao diện sự kiện nằm trong Main; A-55 outbox dùng chung CHỜ lõi): cửa PHÁT sự kiện giữa các module. Bản hiện hành <see cref="InProcessEventPublisher"/> gọi ĐỒNG BỘ mọi <see cref="IEventHandler{TEvent}"/> đã đăng ký DI (dev chốt 2026-11-26, F-11-01 R-11-01-4);
/// chưa outbox, không bảng <c>EventOutbox</c> / <c>EventInbox</c> (R-02-01-34). K77 phát EV-18 (<see cref="HotelCreatedEvent"/>) qua giao diện này TRONG cùng giao dịch, SAU khi ghi bản ghi con và TRƯỚC commit (R-02-01-33).
/// Chữ ký ĐỀ XUẤT của spec [AI-PROPOSED] — đổi sang outbox của lõi khi A-55 xong không đổi chỗ gọi.
/// </summary>
public interface IEventPublisher
{
    /// <summary>
    /// Hàm làm gì: phát một sự kiện. Tham số: <paramref name="event"/> — nội dung sự kiện; <paramref name="ct"/> — token huỷ. Trả về: tác vụ hoàn tất khi MỌI bên nhận đã xử lý xong. Tác dụng phụ: tác dụng phụ của các bên nhận.
    /// Bên nhận ném (vd MOD-11 từ chối EV-18 bằng <see cref="EventRejectedException"/>) ⇒ lỗi nổi ra đây để nơi phát rollback giao dịch (R-02-01-30). Sự kiện chưa có bên nhận ⇒ không ném.
    /// </summary>
    /// <typeparam name="TEvent">Kiểu sự kiện.</typeparam>
    /// <param name="event">Sự kiện cần phát.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi đã phát.</returns>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class;
}

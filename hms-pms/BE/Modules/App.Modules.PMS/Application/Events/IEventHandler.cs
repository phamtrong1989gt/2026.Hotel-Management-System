namespace App.Modules.PMS.Application.Events;

/// <summary>
/// H3 tối thiểu (D-04): bên NHẬN sự kiện kiểu <typeparamref name="TEvent"/> (vd MOD-11 nhận EV-18 để tạo <c>TimeSystem</c> — HOÃN, MOD-11 #24). Module nhận khai bản cài rồi đăng ký DI; bản đầu của <see cref="IEventPublisher"/> CHƯA gọi bên nhận nào
/// (chỉ ghi log) nên hiện chưa có bản cài nào. Chữ ký ĐỀ XUẤT của spec [AI-PROPOSED].
/// </summary>
/// <typeparam name="TEvent">Kiểu sự kiện nhận.</typeparam>
public interface IEventHandler<in TEvent> where TEvent : class
{
    /// <summary>
    /// Hàm làm gì: xử lý một sự kiện. Tham số: <paramref name="event"/> — sự kiện; <paramref name="ct"/> — token huỷ. Trả về: tác vụ hoàn tất. Tác dụng phụ: tuỳ bên nhận.
    /// </summary>
    /// <param name="event">Sự kiện nhận được.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi đã xử lý.</returns>
    Task HandleAsync(TEvent @event, CancellationToken ct = default);
}

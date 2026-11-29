namespace App.Modules.PMS.Application.Events;

/// <summary>
/// H3 tối thiểu (D-04): bên NHẬN sự kiện kiểu <typeparamref name="TEvent"/>. Module nhận khai bản cài rồi đăng ký DI (<c>AddScoped</c>); <see cref="InProcessEventPublisher"/> gọi mọi bản đã đăng ký, ĐỒNG BỘ, trong giao dịch đang mở của nơi phát
/// (vd MOD-11 <c>NightAuditHotelCreatedHandler</c> nhận EV-18 để tạo <c>TimeSystem</c>). Bên nhận KHÔNG tự mở giao dịch riêng, KHÔNG nuốt lỗi; từ chối nghiệp vụ bằng <see cref="EventRejectedException"/>. Chữ ký ĐỀ XUẤT của spec [AI-PROPOSED].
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

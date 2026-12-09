using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-14 nhận EV-24 <see cref="CustomerAnonymizedEvent"/> — K76 (F-14-04 R-14-04-45, 48, 49): che mọi dòng của (khách sạn của phong bì, khách).
/// <para>Vòng sửa 2 (điều phối, decisions #14): chạy TRONG scope / giao dịch của ẩn danh hoá (chung DbContext) như ba bên nhận EV-24 khác của PMS — ẩn danh hoá lùi thì việc che cũng lùi; lỗi che NÉM ra
/// làm ẩn danh hoá thất bại (fail-closed về dữ liệu cá nhân). Khác chữ «bên nhận không ném» của DEV CHỐT 1 — chờ coder chốt.</para>
/// </summary>
public sealed class NotificationCustomerAnonymizedHandler : IEventHandler<CustomerAnonymizedEvent>
{
    private readonly INotificationAddressMasker _masker;
    private readonly IHotelContext _hotelContext;
    private readonly ILogger<NotificationCustomerAnonymizedHandler> _logger;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ che (cùng scope nơi phát), ngữ cảnh khách sạn, log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="masker">Bộ che địa chỉ.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logger">Log máy chủ.</param>
    public NotificationCustomerAnonymizedHandler(INotificationAddressMasker masker, IHotelContext hotelContext, ILogger<NotificationCustomerAnonymizedHandler> logger)
    {
        _masker = masker;
        _hotelContext = hotelContext;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task HandleAsync(CustomerAnonymizedEvent @event, CancellationToken ct = default)
    {
        if (@event is null || @event.CustomerId <= 0 || @event.HotelId <= 0)
        {
            _logger.LogError("EV-24 thiếu mã khách hoặc khách sạn — bỏ qua che địa chỉ nhật ký gửi (ENVELOPE_INVALID)");
            return;
        }

        if (await _hotelContext.GetHotelIdAsync(ct) != @event.HotelId)
            throw new InvalidOperationException("EV-24 mang khách sạn khác ngữ cảnh đang chạy — không che (R-14-04-48).");
        await _masker.MaskCustomerAsync(@event.CustomerId, ct);
    }
}

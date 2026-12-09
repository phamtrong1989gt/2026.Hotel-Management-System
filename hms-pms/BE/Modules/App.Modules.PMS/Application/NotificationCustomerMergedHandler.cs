using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-14 nhận EV-30 <see cref="CustomerMergedEvent"/> (F-14-04 R-14-04-50, phần MOD-14 của K72): đổi CustomerId bị gộp sang khách giữ ở mọi dòng của khách sạn của phong bì; không đổi cột khác.
/// <para>Vòng sửa 2 (decisions #14): TRONG scope / giao dịch của gộp khách (chung DbContext); lỗi NÉM ra làm gộp thất bại (fail-closed) như bên nhận EV-30 của Reservation / StayDeclaration.</para>
/// </summary>
public sealed class NotificationCustomerMergedHandler : IEventHandler<CustomerMergedEvent>
{
    private readonly INotificationAddressMasker _masker;
    private readonly IHotelContext _hotelContext;
    private readonly ILogger<NotificationCustomerMergedHandler> _logger;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ che (cùng scope nơi phát), ngữ cảnh khách sạn, log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="masker">Bộ che / đổi khách.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logger">Log máy chủ.</param>
    public NotificationCustomerMergedHandler(INotificationAddressMasker masker, IHotelContext hotelContext, ILogger<NotificationCustomerMergedHandler> logger)
    {
        _masker = masker;
        _hotelContext = hotelContext;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task HandleAsync(CustomerMergedEvent @event, CancellationToken ct = default)
    {
        if (@event is null || @event.MergedCustomerId <= 0 || @event.KeepCustomerId <= 0 || @event.HotelId <= 0)
        {
            _logger.LogError("EV-30 thiếu mã khách hoặc khách sạn — bỏ qua đổi CustomerId nhật ký gửi (ENVELOPE_INVALID)");
            return;
        }

        if (await _hotelContext.GetHotelIdAsync(ct) != @event.HotelId)
            throw new InvalidOperationException("EV-30 mang khách sạn khác ngữ cảnh đang chạy — không đổi (R-14-04-48).");
        await _masker.ReassignCustomerAsync(@event.MergedCustomerId, @event.KeepCustomerId, ct);
    }
}

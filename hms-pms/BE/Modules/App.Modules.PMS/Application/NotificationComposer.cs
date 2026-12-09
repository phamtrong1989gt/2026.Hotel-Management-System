using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationComposer"/> (F-14-04 R-14-04-7, 8, 14…18, 25). Hồ sơ khách đọc theo danh sách cột cố định, KHÔNG số giấy tờ (R-14-04-25); mọi repository có phạm vi khách sạn (H1).
/// </summary>
public sealed class NotificationComposer : INotificationComposer
{
    private readonly INotificationTemplateRepository _templates;
    private readonly ICustomerRepository _customers;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly IHotelRepository _hotels;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: repository mẫu, khách, đồng ý, khách sạn. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="templates">Repository mẫu.</param>
    /// <param name="customers">Repository khách.</param>
    /// <param name="consents">Repository đồng ý.</param>
    /// <param name="hotels">Repository khách sạn.</param>
    public NotificationComposer(INotificationTemplateRepository templates, ICustomerRepository customers, ICustomerChannelConsentRepository consents, IHotelRepository hotels)
    {
        _templates = templates;
        _customers = customers;
        _consents = consents;
        _hotels = hotels;
    }

    /// <inheritdoc />
    public async Task<NotificationComposeResult> ComposeAsync(NotificationSendRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var template = await _templates.GetByIdAsync(request.TemplateId, cancellationToken: ct);
        if (template is null || !template.IsActive || template.Channel != request.Channel)
            return NotificationComposeResult.Skip(NotificationReasonCodes.TemplateInactive);   // R-14-04-7 (2)

        var values = new Dictionary<string, string?>(request.Values, StringComparer.Ordinal);
        await AddHotelValuesAsync(request.HotelId, values, ct);

        string? address = null;
        if (request.Channel != ENotificationChannel.Internal)
        {
            if (request.CustomerId is { } customerId)
            {
                var customer = (await _customers.SearchAsync(
                    predicate: x => x.Id == customerId,
                    select: x => new Customer { Id = x.Id, HotelId = x.HotelId, FullName = x.FullName, Phone = x.Phone, Email = x.Email, IsAnonymized = x.IsAnonymized },
                    cancellationToken: ct)).FirstOrDefault();
                if (customer is null)
                    return NotificationComposeResult.Skip(NotificationReasonCodes.NoRecipient);   // R-14-04-2
                if (customer.IsAnonymized)
                    return NotificationComposeResult.Skip(NotificationReasonCodes.Anonymized);
                if (!values.TryGetValue(NotificationVariables.GuestName, out var guest) || string.IsNullOrWhiteSpace(guest))
                    values[NotificationVariables.GuestName] = customer.FullName;
            }

            if (NotificationLogRules.NeedsConsent(request.TriggerCode))
            {
                if (request.CustomerId is not { } consentCustomer)
                    return NotificationComposeResult.Skip(NotificationReasonCodes.NoConsent);   // không có hồ sơ khách để có đồng ý (enums.md)
                var channel = request.Channel;
                var allowed = await _consents.AnyAsync(x => x.CustomerId == consentCustomer && x.Channel == channel && x.IsAllowed, ct);
                if (!allowed)
                    return NotificationComposeResult.Skip(NotificationReasonCodes.NoConsent);
            }

            address = NotificationLogRules.NormalizeAddress(request.Channel, request.Address);
            if (address is null)
                return NotificationComposeResult.Skip(NotificationReasonCodes.NoAddress);   // R-14-04-16, 17
        }

        var built = request.IsDataUnreadable ? null : NotificationContentBuilder.Build(template.Subject, template.BodyTemplate, values, request.Channel);
        if (built is null)
            return new(NotificationComposeKind.Fail, NotificationReasonCodes.DataUnreadable, address, null, null, template.Code);   // R-14-04-15 (b)

        return new(NotificationComposeKind.Ready, null, address, built.Value.Subject, built.Value.Body, template.Code);
    }

    /// <summary>Hàm làm gì: thêm biến thông tin khách sạn (tên, địa chỉ, liên hệ, điều khoản, OptOutText) — không ghi đè biến người gọi đã có. Tác dụng phụ: một lần đọc Hotel.</summary>
    private async Task AddHotelValuesAsync(int hotelId, Dictionary<string, string?> values, CancellationToken ct)
    {
        var hotel = await _hotels.GetByIdAsync(hotelId, cancellationToken: ct);
        if (hotel is null)
            return;
        values.TryAdd(NotificationVariables.HotelName, hotel.Name);
        values.TryAdd(NotificationVariables.HotelAddress, hotel.Address);
        values.TryAdd(NotificationVariables.HotelPhone, hotel.Phone);
        values.TryAdd(NotificationVariables.HotelEmail, hotel.Email);
        values.TryAdd(NotificationVariables.BookingTerms, hotel.BookingTerms);
        values.TryAdd(NotificationVariables.OptOutText, OptOut(hotel));
    }

    /// <summary>[Rule] R-14-04-15 (d): không có cả điện thoại lẫn email ⇒ chuỗi rỗng. Câu chữ [AI-PROPOSED] (OQ-M14-022 chờ pháp chế).</summary>
    private static string OptOut(Hotel hotel)
    {
        var contacts = new[] { hotel.Phone, hotel.Email }.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        return contacts.Count == 0 ? string.Empty : string.Format(CultureInfo.InvariantCulture, "Để ngừng nhận thông báo, vui lòng liên hệ {0}.", string.Join(" / ", contacts));
    }
}

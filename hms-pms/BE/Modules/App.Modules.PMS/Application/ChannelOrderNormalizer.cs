using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chuẩn hoá một thông báo đơn của Hotel Link (R-16-06-4, -6, -11): giữ ĐÚNG các trường quy định, cắt độ dài, xếp dòng phòng theo mã phòng rồi ngày, số bỏ số 0 thừa ⇒ Hotel Link đổi thứ tự trường / cách viết số
/// không sinh phiên bản giả. Hàm thuần, không đụng CSDL.
/// </summary>
public static class ChannelOrderNormalizer
{
    /// <summary>Số phòng tối đa của một dòng còn coi là dữ liệu thật (trần cứng để không nở danh sách vô hạn).</summary>
    public const int MaxQuantity = 1000;

    public const int MaxNights = 1000;

    private const decimal MaxAmount = 9999999999999999m;
    private const int NoteMaxLength = 1000;
    private const int MaxExtras = 100;

    private static readonly JsonSerializerOptions _json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Loại thông báo; chữ lạ ⇒ <c>null</c> (R-16-06-5).</summary>
    public static EChannelNotificationType? TypeOf(string? notificationType) => notificationType?.Trim().ToUpperInvariant() switch
    {
        "NEW" => EChannelNotificationType.New,
        "MODIFIED" => EChannelNotificationType.Modified,
        "CANCELLED" => EChannelNotificationType.Cancelled,
        _ => null,
    };

    /// <summary>Đọc lại <c>ChannelOrder.Content</c>; hỏng / trống ⇒ nội dung rỗng.</summary>
    public static ChannelOrderContent Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new ChannelOrderContent();
        try
        {
            return JsonSerializer.Deserialize<ChannelOrderContent>(json, _json) ?? new ChannelOrderContent();
        }
        catch (JsonException)
        {
            return new ChannelOrderContent();
        }
    }

    public static string Write(ChannelOrderContent content) => JsonSerializer.Serialize(content, _json);

    /// <summary>
    /// Chuẩn hoá <paramref name="booking"/> (đã có mã đơn ≤ 100 ký tự và loại đã nhận ra). <paramref name="today"/> = ngày dùng thay khi đơn thiếu ngày (cột ngày NOT NULL — [AI-PROPOSED]).
    /// </summary>
    public static ChannelOrderNormalized Normalize(HotelLinkBooking booking, EChannelNotificationType type, DateTime today)
    {
        var code = booking.BookingId!.Trim();
        string? invalid = null;
        void Invalid(string message) => invalid ??= message;

        var arrival = booking.CheckIn?.ToDateTime(TimeOnly.MinValue);
        var departure = booking.CheckOut?.ToDateTime(TimeOnly.MinValue);
        if (arrival is null)
            Invalid("Đơn thiếu ngày nhận phòng");
        if (departure is null)
            Invalid("Đơn thiếu ngày trả phòng");
        if (arrival is { } a && departure is { } d)
        {
            if (d <= a)
                Invalid("Ngày trả phòng không sau ngày nhận phòng");
            else if ((d - a).Days > MaxNights)
                Invalid("Số đêm của đơn quá lớn");
        }

        var rooms = new List<ChannelOrderRoomLine>();
        foreach (var source in booking.Rooms ?? [])
        {
            if (source is null)
                continue;
            var roomCode = Cut(source.RoomId, ChannelRoomMap.CodeMaxLength) ?? string.Empty;
            if (roomCode.Length == 0)
                Invalid("Đơn có dòng phòng thiếu mã loại phòng");
            var quantity = source.Quantity ?? 1;
            if (quantity != decimal.Truncate(quantity) || quantity < 1 || quantity > MaxQuantity)
            {
                Invalid("Số phòng của một dòng không hợp lệ");
                quantity = 0;
            }

            var nights = (source.RoomRate?.RatePerNights ?? [])
                .Where(x => x?.Date is not null)
                .Select(x => new ChannelOrderNight { Date = x.Date!.Value, Price = Trimmed(x.Rate) })
                .OrderBy(x => x.Date).ThenBy(x => x.Price)
                .ToList();
            if (nights.Count > MaxNights || nights.GroupBy(x => x.Date).Any(g => g.Count() > 1))
                Invalid("Giá theo đêm của đơn có ngày trùng");
            if (nights.Any(x => x.Price is > MaxAmount or < -MaxAmount))
            {
                Invalid("Giá phòng quá lớn");
                nights.ForEach(x => x.Price = x.Price is > MaxAmount or < -MaxAmount ? null : x.Price);
            }

            rooms.Add(new ChannelOrderRoomLine
            {
                RoomCode = roomCode,
                RoomName = Cut(source.RoomType ?? source.RoomCode, 200),
                Quantity = (int)quantity,
                Adults = People(source.Adults) + People(source.ExtraAdults),
                Children = People(source.Children) + People(source.ExtraChildren),
                Babies = People(source.Infants),
                Amount = Trimmed(source.Amount),
                Nights = nights,
            });
        }

        rooms = rooms.OrderBy(x => x.RoomCode, StringComparer.Ordinal)
            .ThenBy(x => x.Nights.Count > 0 ? x.Nights[0].Date : DateOnly.MinValue)
            .ThenBy(x => JsonSerializer.Serialize(x, _json), StringComparer.Ordinal)
            .ToList();
        if (rooms.Count == 0 && type != EChannelNotificationType.Cancelled)
            Invalid("Đơn không có dòng phòng");

        var currency = Cut(booking.CurrencyISO, ChannelOrder.CurrencyMaxLength)?.ToUpperInvariant() ?? "VND";
        var total = Trimmed(booking.Amount);
        if (total is > MaxAmount or < -MaxAmount)
        {
            Invalid("Tổng tiền của đơn quá lớn");
            total = null;
        }

        var guest = booking.Guests;
        var content = new ChannelOrderContent
        {
            GuestName = Cut(string.Join(' ', new[] { guest?.FirstName?.Trim(), guest?.LastName?.Trim() }.Where(x => !string.IsNullOrEmpty(x))), ChannelOrder.GuestNameMaxLength),
            Phone = Cut(guest?.Phone, 50),
            Email = Cut(guest?.Email, 200),
            Country = Cut(guest?.CountryCode ?? guest?.Country, 100),
            SourceCode = Cut(booking.BookingSourceCode, 50),
            Rooms = rooms,
            TotalAmount = total,
            CurrencyCode = currency,
            Deposit = Trimmed(booking.Deposit),
            TaxFee = Trimmed(booking.TaxFee),
            TaxFeeOnArrival = Trimmed(booking.TaxFeeOnArrival),
            Discount = Cut(booking.Discount, 50),
            PayAtHotel = Cut(booking.PayAtHotel, 50),
            PaymentFee = Trimmed(booking.PaymentFee),
            Extras = (booking.BookingExtras ?? []).Where(x => x is not null).Take(MaxExtras)
                .Select(x => new ChannelOrderExtra { Name = Cut(x.ServiceName, 200), Quantity = Trimmed(x.Quantity), Amount = Trimmed(x.Amount) })
                .OrderBy(x => x.Name, StringComparer.Ordinal).ThenBy(x => x.Quantity).ThenBy(x => x.Amount)
                .ToList(),
            Note = Cut(booking.Comments, NoteMaxLength),
        };

        var sourceName = Cut(booking.BookingSource?.Name, ChannelOrder.SourceNameMaxLength);
        var otaReference = Cut(booking.ExtBookingRef, ChannelOrder.CodeMaxLength);
        var from = (arrival ?? departure ?? today).Date;
        var to = departure is { } end && end.Date >= from ? end.Date : from;
        var json = Write(content);
        var hash = Hash(string.Join('\n', ((int)type).ToString(CultureInfo.InvariantCulture), otaReference, sourceName,
            arrival?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), departure?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), json));
        var roomCount = rooms.Sum(x => x.Quantity);
        var roomsText = string.Join(", ", rooms.GroupBy(x => x.RoomName ?? x.RoomCode).Select(g => (Count: g.Sum(x => x.Quantity), Name: g.Key))
            .Select(x => x.Count > 1 ? $"{x.Count} {x.Name}" : x.Name));

        return new ChannelOrderNormalized(code, type, content, json, hash)
        {
            OtaReference = otaReference,
            SourceName = sourceName,
            ArrivalDate = from,
            DepartureDate = to,
            RoomCount = roomCount,
            RoomsText = Cut(roomsText, ChannelOrder.RoomsTextMaxLength),
            TotalAmount = Math.Round(total ?? 0, 2, MidpointRounding.AwayFromZero),
            InvalidReason = invalid,
        };
    }

    /// <summary>Bản tối giản của đơn không đọc / không ghi được: chỉ mã đơn và loại, ngày = hôm nay, không phòng, không tiền; vào «Cần xử lý».
    /// Băm theo mã + loại + chuỗi thô ⇒ lượt sau cùng đơn đó không sinh thêm dòng.</summary>
    public static ChannelOrderNormalized Unreadable(HotelLinkBooking booking, EChannelNotificationType type, DateTime today)
    {
        var code = booking.BookingId!.Trim();
        string raw;
        try
        {
            raw = JsonSerializer.Serialize(booking, _json);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            raw = string.Empty;
        }

        var content = new ChannelOrderContent { CurrencyCode = "VND" };
        var hash = Hash(string.Join('\n', "KHONG_DOC", code.ToUpperInvariant(), ((int)type).ToString(CultureInfo.InvariantCulture), raw));
        return new ChannelOrderNormalized(code, type, content, Write(content), hash)
        {
            ArrivalDate = today.Date, DepartureDate = today.Date, InvalidReason = ChannelOrderReasons.MsgUnreadable, Manual = true, Source = booking,
        };
    }

    public static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static int People(decimal? value) => value is { } number && number > 0 ? (int)Math.Min(number, 100) : 0;

    /// <summary>900000.00 và 900000 là CÙNG một số ⇒ bỏ số 0 thừa để cùng một chuỗi JSON.</summary>
    private static decimal? Trimmed(decimal? value) => value is { } number ? number / 1.0000000000000000000000000000m : null;

    private static string? Cut(string? text, int max)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }
}

using System.Globalization;
using System.Text.Json;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationTargetReader"/>. Đọc trực tiếp <c>Reservation</c> / <c>ReservationRoom</c> / <c>ReservationRoomCustomer</c> / <c>Customer</c> / <c>Room</c> / <c>RoomType</c> / <c>Hotel</c> (chưa có khung nhìn VW-04, VW-21 — F-14-05 Còn mở);
/// khách chỉ đọc cột cố định, KHÔNG số giấy tờ (R-14-04-25). Ngày dd/MM/yyyy, giờ HH:mm (R-14-04-14).
/// </summary>
public sealed class NotificationTargetReader : INotificationTargetReader
{
    private const int MaxRoomCodes = 5;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly ICustomerRepository _customers;
    private readonly IRoomRepository _physicalRooms;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IHotelRepository _hotels;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: các repository chỉ đọc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="reservations">Đơn.</param>
    /// <param name="rooms">Phòng-đơn.</param>
    /// <param name="roomCustomers">Khách ở phòng.</param>
    /// <param name="customers">Khách.</param>
    /// <param name="physicalRooms">Phòng.</param>
    /// <param name="roomTypes">Loại phòng.</param>
    /// <param name="hotels">Khách sạn.</param>
    public NotificationTargetReader(IReservationRepository reservations, IReservationRoomRepository rooms, IReservationRoomCustomerRepository roomCustomers, ICustomerRepository customers,
        IRoomRepository physicalRooms, IRoomTypeRepository roomTypes, IHotelRepository hotels)
    {
        _reservations = reservations;
        _rooms = rooms;
        _roomCustomers = roomCustomers;
        _customers = customers;
        _physicalRooms = physicalRooms;
        _roomTypes = roomTypes;
        _hotels = hotels;
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, string?>> ReadValuesAsync(string trigger, int? reservationId, int? reservationRoomId, int? customerId, string? renderContext, CancellationToken ct = default)
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (reservationId is { } rid)
        {
            var reservation = (await _reservations.SearchAsync(predicate: x => x.Id == rid, cancellationToken: ct)).FirstOrDefault();
            if (reservation is not null)
            {
                values[NotificationVariables.BookingReference] = reservation.BookingReference;
                values[NotificationVariables.GuestName] = reservation.OrdererFullName;
                if (reservation.HoldUntil is { } hold)
                    values[NotificationVariables.HoldUntil] = hold.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
                var rooms = await _rooms.SearchAsync(predicate: x => x.ReservationId == rid, orderBy: q => q.OrderBy(x => x.CheckOutTime).ThenBy(x => x.Id), cancellationToken: ct);
                var focus = reservationRoomId is { } rrid ? rooms.FirstOrDefault(x => x.Id == rrid) : rooms.FirstOrDefault(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) ?? rooms.FirstOrDefault();
                if (focus is not null)
                {
                    values[NotificationVariables.CheckInDate] = focus.CheckInTime.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                    values[NotificationVariables.CheckOutDate] = focus.CheckOutTime.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                    values[NotificationVariables.CheckInTime] = focus.CheckInTime.ToString("HH:mm", CultureInfo.InvariantCulture);
                    values[NotificationVariables.CheckOutTime] = focus.CheckOutTime.ToString("HH:mm", CultureInfo.InvariantCulture);
                    var typeId = focus.RoomTypeId;
                    values[NotificationVariables.RoomTypeName] = (await _roomTypes.SearchAsync(predicate: x => x.Id == typeId, select: x => x.Name, cancellationToken: ct)).FirstOrDefault();
                }

                var roomIds = rooms.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
                if (roomIds.Count > 0)
                {
                    var codes = await _physicalRooms.SearchAsync(predicate: x => roomIds.Contains(x.Id), orderBy: q => q.OrderBy(x => x.Code), select: x => x.Code, cancellationToken: ct);
                    values[NotificationVariables.RoomCode] = codes.Count <= MaxRoomCodes
                        ? string.Join(", ", codes)
                        : string.Join(", ", codes.Take(MaxRoomCodes)) + string.Format(CultureInfo.InvariantCulture, " và {0} phòng khác", codes.Count - MaxRoomCodes);
                }
            }
        }

        if (customerId is { } cid)
        {
            var name = (await _customers.SearchAsync(predicate: x => x.Id == cid, select: x => x.FullName, cancellationToken: ct)).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(name))
                values[NotificationVariables.GuestName] = name;
        }

        if (!string.IsNullOrWhiteSpace(renderContext))
            AddContextValues(renderContext, values);
        return values;
    }

    /// <inheritdoc />
    public async Task<string?> CheckAsync(string trigger, int? reservationId, int? reservationRoomId, int? customerId, DateTime? targetDate, DateTime? businessDate, DateTime now, CancellationToken ct = default)
    {
        switch (trigger)
        {
            case NotificationTriggerCodes.BookingConfirmed:
            case NotificationTriggerCodes.ReservationChanged:
                if (reservationId is not { } r1)
                    return NotificationReasonCodes.StateChanged;
                return await _rooms.AnyAsync(x => x.ReservationId == r1 && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct)
                    ? null : NotificationReasonCodes.StateChanged;

            case NotificationTriggerCodes.WelcomeCheckIn:
                if (reservationRoomId is not { } rr)
                    return NotificationReasonCodes.StateChanged;
                return await _rooms.AnyAsync(x => x.Id == rr && x.Status == EReservationRoomStatus.Checkin, ct) ? null : NotificationReasonCodes.StateChanged;

            case NotificationTriggerCodes.CheckInReminder:
            {
                if (reservationId is not { } r2 || targetDate is not { } t2)
                    return NotificationReasonCodes.StateChanged;
                var next = t2.Date.AddDays(1);
                var day = t2.Date;
                if (!await _rooms.AnyAsync(x => x.ReservationId == r2 && x.Status == EReservationRoomStatus.Booked && x.CheckInTime >= day && x.CheckInTime < next, ct))
                    return NotificationReasonCodes.StateChanged;
                return businessDate is { } d2 && d2.Date > day ? NotificationReasonCodes.Expired : null;
            }

            case NotificationTriggerCodes.CheckOutReminder:
            {
                if (reservationId is not { } r3 || targetDate is not { } t3)
                    return NotificationReasonCodes.StateChanged;
                var day = t3.Date;
                var next = day.AddDays(1);
                var rooms = await _rooms.SearchAsync(predicate: x => x.ReservationId == r3 && x.Status == EReservationRoomStatus.Checkin && x.RentalType == ERentalType.Day && x.CheckOutTime >= day && x.CheckOutTime < next, cancellationToken: ct);
                if (rooms.Count == 0)
                    return NotificationReasonCodes.StateChanged;
                var hotelStd = await HotelCheckOutAsync(rooms[0].HotelId, ct);
                return rooms.Any(x => now < day.Add((x.StdCheckOutTime ?? hotelStd).ToTimeSpan())) ? null : NotificationReasonCodes.Expired;
            }

            case NotificationTriggerCodes.BirthdayGreeting:
            {
                if (customerId is not { } c4 || targetDate is not { } t4)
                    return NotificationReasonCodes.StateChanged;
                var anonymized = (await _customers.SearchAsync(predicate: x => x.Id == c4, select: x => (bool?)x.IsAnonymized, cancellationToken: ct)).FirstOrDefault();
                if (anonymized is null or true)
                    return NotificationReasonCodes.StateChanged;
                var roomIds = await _roomCustomers.SearchAsync(predicate: x => x.CustomerId == c4 && x.CheckOutTime == null, select: x => x.ReservationRoomId, cancellationToken: ct);
                if (roomIds.Count == 0 || !await _rooms.AnyAsync(x => roomIds.Contains(x.Id) && x.Status == EReservationRoomStatus.Checkin, ct))
                    return NotificationReasonCodes.StateChanged;
                return businessDate is { } d4 && d4.Date > t4.Date ? NotificationReasonCodes.Expired : null;
            }

            case NotificationTriggerCodes.HoldUntilAlert:
            {
                if (reservationId is not { } r5 || targetDate is not { } t5)
                    return NotificationReasonCodes.StateChanged;
                var reservation = (await _reservations.SearchAsync(predicate: x => x.Id == r5, cancellationToken: ct)).FirstOrDefault();
                if (reservation is null || !reservation.IsHold || reservation.HoldUntil is not { } hold || hold.Date != t5.Date)
                    return NotificationReasonCodes.StateChanged;
                return await _rooms.AnyAsync(x => x.ReservationId == r5 && x.Status == EReservationRoomStatus.Booked, ct) ? null : NotificationReasonCodes.StateChanged;
            }

            default:
                return null;   // EV-09, EV-12: việc đã xảy ra, không kiểm (R-14-04-33)
        }
    }

    /// <summary>Hàm làm gì: giờ chuẩn trả phòng hiện hành của khách sạn (CF-07; chuỗi HH:mm). Trả về: giờ (mặc định 12:00 khi sai dạng). Tác dụng phụ: một lần đọc.</summary>
    private async Task<TimeOnly> HotelCheckOutAsync(int hotelId, CancellationToken ct)
    {
        var hotel = await _hotels.GetByIdAsync(hotelId, cancellationToken: ct);
        return hotel is not null && TimeOnly.TryParse(hotel.SettingCheckOutTime, CultureInfo.InvariantCulture, out var t) ? t : new TimeOnly(12, 0);
    }

    /// <summary>Hàm làm gì: thêm biến từ RenderContext JSON (bỏ GuestName / BuyerName — không lưu tên); JSON hỏng ⇒ bỏ qua. Tác dụng phụ: không.</summary>
    private static void AddContextValues(string renderContext, Dictionary<string, string?> values)
    {
        try
        {
            var map = JsonSerializer.Deserialize<Dictionary<string, string?>>(renderContext);
            if (map is null)
                return;
            foreach (var (key, value) in map)
                if (NotificationVariables.All.ContainsKey(key) && key is not (NotificationVariables.GuestName or NotificationVariables.BuyerName))
                    values[key] = value;
        }
        catch (JsonException)
        {
            // Ngữ cảnh cũ không phải JSON ⇒ bỏ qua; biến bắt buộc thiếu sẽ ra Failed KHONG_DOC_DUOC_DU_LIEU (R-14-04-14).
        }
    }
}

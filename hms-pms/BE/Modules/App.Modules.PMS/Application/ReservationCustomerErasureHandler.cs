using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-06 nhận EV-24 / EV-30 TỐI THIỂU (A-129 mục 5; F-03-05 R-03-05-22, F-03-07 R-03-07-26) — tệp MỚI, không sửa tệp của #28; chạy ĐỒNG BỘ trong giao dịch của lệnh MOD-03 (H3, A-55 chờ outbox).
/// <para>EV-24: che bản sao người đặt của MỌI đơn có <c>OrdererCustomerId</c> = khách (cùng <c>HotelId</c> phong bì): <c>OrdererFullName</c> = «ĐÃ ẨN DANH», <c>OrdererPhone</c> / <c>OrdererEmail</c> trống; giữ <c>OrdererCustomerId</c>.</para>
/// <para>EV-30: chuyển <c>Reservation.OrdererCustomerId</c> và <c>ReservationRoomCustomer.CustomerId</c> từ hồ sơ bị gộp sang hồ sơ giữ; phòng-đơn ĐÃ có hồ sơ giữ thì giữ nguyên dòng của hồ sơ bị gộp (không nhân đôi khách trong phòng) [AI-PROPOSED].</para>
/// Nhật ký: MỘT dòng mỗi thay đổi, LUÔN dưới đối tượng <c>Reservation</c> (dòng khách ở phòng ghi dưới đơn của phòng-đơn — A-146, như mọi nhật ký của module), không giá trị cá nhân. Chạy lặp không đổi gì lần hai.
/// </summary>
public sealed class ReservationCustomerErasureHandler : IEventHandler<CustomerAnonymizedEvent>, IEventHandler<CustomerMergedEvent>
{
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly ILogService _logService;

    /// <summary>Hàm làm gì: khởi tạo bộ nhận. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="reservations">Đơn (có phạm vi khách sạn).</param>
    /// <param name="roomCustomers">Khách ở phòng (có phạm vi khách sạn).</param>
    /// <param name="reservationRooms">Phòng-đơn (có phạm vi khách sạn) — tra đơn của dòng khách để ghi nhật ký dưới Reservation.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    public ReservationCustomerErasureHandler(IReservationRepository reservations, IReservationRoomCustomerRepository roomCustomers, IReservationRoomRepository reservationRooms, ILogService logService)
    {
        _reservations = reservations;
        _roomCustomers = roomCustomers;
        _reservationRooms = reservationRooms;
        _logService = logService;
    }

    /// <inheritdoc />
    public async Task HandleAsync(CustomerAnonymizedEvent @event, CancellationToken ct = default)
    {
        var hotelId = @event.HotelId;
        var customerId = @event.CustomerId;
        var rows = await _reservations.SearchAsync(false, x => x.HotelId == hotelId && x.OrdererCustomerId == customerId, q => q.OrderBy(x => x.Id), cancellationToken: ct);
        var changed = false;
        foreach (var reservation in rows)
        {
            if (reservation.OrdererFullName == CustomerRules.AnonymizedLabel && reservation.OrdererPhone == null && reservation.OrdererEmail == null)
                continue;   // đã che
            reservation.OrdererFullName = CustomerRules.AnonymizedLabel;
            reservation.OrdererPhone = null;
            reservation.OrdererEmail = null;
            _reservations.Update(reservation);
            await _logService.AddLogAsync("Reservation", reservation.Id, $"OrdererFullName, OrdererPhone, OrdererEmail: đã che (ẩn danh hoá khách #{customerId})");
            changed = true;
        }
        if (changed)
            await _reservations.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task HandleAsync(CustomerMergedEvent @event, CancellationToken ct = default)
    {
        var hotelId = @event.HotelId;
        var mergedId = @event.MergedCustomerId;
        var keepId = @event.KeepCustomerId;
        var changed = false;

        foreach (var reservation in await _reservations.SearchAsync(false, x => x.HotelId == hotelId && x.OrdererCustomerId == mergedId, q => q.OrderBy(x => x.Id), cancellationToken: ct))
        {
            reservation.OrdererCustomerId = keepId;
            _reservations.Update(reservation);
            await _logService.AddLogAsync("Reservation", reservation.Id, $"OrdererCustomerId: {mergedId} → {keepId} (gộp khách)");
            changed = true;
        }

        var guests = await _roomCustomers.SearchAsync(false, x => x.HotelId == hotelId && (x.CustomerId == mergedId || x.CustomerId == keepId), q => q.OrderBy(x => x.Id), cancellationToken: ct);
        var keeperRooms = guests.Where(x => x.CustomerId == keepId).Select(x => x.ReservationRoomId).ToHashSet();
        var moving = guests.Where(x => x.CustomerId == mergedId && !keeperRooms.Contains(x.ReservationRoomId)).ToList();
        var roomIds = moving.Select(x => x.ReservationRoomId).Distinct().ToList();
        var owners = roomIds.Count == 0 ? [] : (await _reservationRooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.ReservationId);
        var ownerIds = owners.Values.Distinct().ToList();
        var orders = ownerIds.Count == 0 ? [] : (await _reservations.GetAllAsync(x => ownerIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        foreach (var guest in moving)
        {
            guest.CustomerId = keepId;
            _roomCustomers.Update(guest);
            var text = $"Khách ở phòng #{guest.Id} của phòng-đơn {guest.ReservationRoomId}: CustomerId: {mergedId} → {keepId} (gộp khách)";
            if (owners.TryGetValue(guest.ReservationRoomId, out var ownerId) && orders.TryGetValue(ownerId, out var order))
                await _logService.AddLogAsync("Reservation", order.Id, text);   // nhật ký của module nằm dưới ĐƠN (A-146)
            else
                await _logService.AddLogAsync("ReservationRoomCustomer", guest.Id, text);   // phòng-đơn / đơn không đọc được (dữ liệu lệch) — vẫn để lại dấu vết
            changed = true;
        }
        if (changed)
            await _reservations.SaveChangesAsync(ct);
    }
}

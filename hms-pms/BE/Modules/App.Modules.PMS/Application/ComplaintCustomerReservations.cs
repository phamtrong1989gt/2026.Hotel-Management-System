using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-13 (Complaint) — tìm các đơn của (các) khách cho kiểm GATE-11 và bộ nhận EV-24 (F-13-01 R-13-01-29/33): đơn có khách là người đặt (<c>Reservation.OrdererCustomerId</c>, VW-04)
/// HỢP đơn có khách ở phòng (<c>ReservationRoomCustomer.CustomerId</c> → <c>ReservationRoom.ReservationId</c>, VW-21, gồm cả khách đã rời phòng), bỏ trùng. Repository có phạm vi ⇒ CHỈ khách sạn đang mở (D75).
/// Tệp MỚI của đợt 2 Customer (A-121 mục 2) — không sửa luồng của #41. Chỉ đọc.
/// </summary>
public static class ComplaintCustomerReservations
{
    /// <summary>
    /// Hàm làm gì: ánh xạ mã khách → tập mã đơn. Tham số: <paramref name="customerIds"/> — mã khách; ba repository có phạm vi; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển (khách → mã đơn). Tác dụng phụ: chỉ đọc (3 truy vấn).
    /// </summary>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="roomCustomers">Repository khách ở phòng.</param>
    /// <param name="reservationRooms">Repository phòng-đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách → mã đơn.</returns>
    public static async Task<Dictionary<int, HashSet<int>>> ByCustomerAsync(
        IReadOnlyCollection<int> customerIds, IReservationRepository reservations, IReservationRoomCustomerRepository roomCustomers, IReservationRoomRepository reservationRooms, CancellationToken ct)
    {
        var map = customerIds.Distinct().ToDictionary(x => x, _ => new HashSet<int>());
        if (map.Count == 0)
            return map;
        var ids = map.Keys.ToList();

        var ordered = await reservations.SearchAsync(x => x.OrdererCustomerId != null && ids.Contains(x.OrdererCustomerId.Value), select: x => new { x.Id, x.OrdererCustomerId }, cancellationToken: ct);
        foreach (var row in ordered)
            map[row.OrdererCustomerId!.Value].Add(row.Id);

        var guests = await roomCustomers.SearchAsync(x => ids.Contains(x.CustomerId), select: x => new { x.ReservationRoomId, x.CustomerId }, cancellationToken: ct);
        if (guests.Count > 0)
        {
            var roomIds = guests.Select(x => x.ReservationRoomId).Distinct().ToList();
            var rooms = (await reservationRooms.SearchAsync(x => roomIds.Contains(x.Id), select: x => new { x.Id, x.ReservationId }, cancellationToken: ct))
                .ToDictionary(x => x.Id, x => x.ReservationId);
            foreach (var guest in guests)
            {
                if (rooms.TryGetValue(guest.ReservationRoomId, out var reservationId))
                    map[guest.CustomerId].Add(reservationId);
            }
        }
        return map;
    }
}

using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>EV-08 — phòng-đơn vừa Check-out (F-06-07 R-06-07-31, -32): phòng, ngày hệ thống, giờ rời thực, trạng thái buồng phòng trước Check-out. Phát trong TX-04, trước commit; phần đồng bộ của MOD-05 chưa có bên nhận (gap đợt 2).</summary>
public sealed record ReservationRoomCheckedOutEvent(int HotelId, int ReservationId, int ReservationRoomId, int RoomId, DateTime SystemDate, DateTime ActualCheckOutTime, EHousekeepingStatus? PrevHousekeepingStatus, string? BatchId = null)
{
    /// <summary>Giờ máy THẬT lúc ghi Check-out (R-05-03-24): MOD-05 so và đóng dấu buồng phòng trên cùng đồng hồ với cập nhật tay; trống ⇒ dùng <see cref="ActualCheckOutTime"/>.</summary>
    public DateTime? CheckedOutAt { get; init; }
}

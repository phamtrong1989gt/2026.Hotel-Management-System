namespace App.Modules.PMS.Application.Events;

/// <summary>EV-03 — phòng-đơn vừa Check-in (F-06-05 R-06-05-23): mã phòng-đơn, <c>RoomId</c>, khách trong phòng, ngày hệ thống, <c>ActualCheckInTime</c>; <c>BatchId</c> trống (lô là đợt 4). Phát trong giao dịch, trước commit.</summary>
public sealed record ReservationRoomCheckedInEvent(
    int HotelId, int ReservationId, int ReservationRoomId, int RoomId, IReadOnlyList<ReservationCheckedInGuest> Guests, DateTime SystemDate, DateTime ActualCheckInTime);

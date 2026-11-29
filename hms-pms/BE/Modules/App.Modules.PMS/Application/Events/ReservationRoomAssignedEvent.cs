namespace App.Modules.PMS.Application.Events;

/// <summary>EV-02 — phòng-đơn vừa được gán / sửa phòng (F-06-03 R-06-03-14): mã phòng-đơn, <c>RoomId</c>, khoảng ngày. Phát trong giao dịch, trước commit.</summary>
public sealed record ReservationRoomAssignedEvent(int HotelId, int ReservationId, int ReservationRoomId, int RoomId, DateTime From, DateTime To);

namespace App.Modules.PMS.Application.Events;

/// <summary>EV-04 — phòng-đơn Checkin vừa đổi phòng (F-06-06 R-06-06-27): phòng / loại phòng cũ và mới, thời điểm. Phát trong TX-02, trước commit; phần đồng bộ của MOD-05 (đặt phòng cũ Dirty) chưa có bên nhận (gap đợt 2).</summary>
public sealed record ReservationRoomMovedEvent(int HotelId, int ReservationId, int ReservationRoomId, int FromRoomId, int ToRoomId, int FromRoomTypeId, int ToRoomTypeId, DateTime MovedAt);

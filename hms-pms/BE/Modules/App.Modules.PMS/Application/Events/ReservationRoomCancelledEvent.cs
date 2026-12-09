using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>EV-09 — phòng-đơn vừa Huỷ hoặc NoShow (F-06-08 R-06-08-19): loại (<see cref="EReservationRoomStatus.Cancel"/> / <see cref="EReservationRoomStatus.NoShow"/>), lý do, mã lần thao tác. Phát trong TX-06, trước commit.</summary>
public sealed record ReservationRoomCancelledEvent(int HotelId, int ReservationId, int ReservationRoomId, EReservationRoomStatus Kind, string? Reason, string RequestId, string? BatchId = null);

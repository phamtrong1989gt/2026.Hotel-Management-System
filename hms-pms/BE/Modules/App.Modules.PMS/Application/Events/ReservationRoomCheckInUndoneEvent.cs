namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-25 — Check-in của phòng-đơn vừa được HOÀN TÁC (F-06-10 R-06-10-18): mã đơn, mã phòng-đơn, phòng, lý do, ngày hệ thống, mã lần thao tác. Phát trong TX-03, trước commit;
/// bên nhận MOD-07 (huỷ hồ sơ khai báo chưa khai báo) nối sau; MOD-05 / MOD-14 KHÔNG nhận. Không dữ liệu cá nhân của khách (Q-62).
/// </summary>
public sealed record ReservationRoomCheckInUndoneEvent(int HotelId, int ReservationId, int ReservationRoomId, int RoomId, string Reason, DateTime SystemDate, string RequestId);

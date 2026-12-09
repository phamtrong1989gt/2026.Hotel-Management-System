using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-28 — Huỷ hoặc NoShow của phòng-đơn vừa được HOÀN TÁC (F-06-15 R-06-15-16): mã đơn, mã phòng-đơn, loại cũ (<see cref="EReservationRoomStatus.Cancel"/> / <see cref="EReservationRoomStatus.NoShow"/>),
/// lý do, ngày hệ thống, phòng đã bị bỏ gán vì phòng-đơn khác giữ (R-06-15-12), mã lần thao tác. Phát trong TX-06, trước commit. MOD-07 làm mới hồ sơ khai báo (không đồng bộ);
/// MOD-05 / MOD-14 KHÔNG nhận. Hoàn tác KHÔNG phát EV-01 / EV-09.
/// </summary>
public sealed record ReservationRoomCancelUndoneEvent(int HotelId, int ReservationId, int ReservationRoomId, EReservationRoomStatus PreviousKind, string Reason, DateTime SystemDate, int? ReleasedRoomId, string RequestId);

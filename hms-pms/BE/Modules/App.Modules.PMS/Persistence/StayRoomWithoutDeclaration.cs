namespace App.Modules.PMS.Persistence;

/// <summary>Phòng-đơn đang Checkin chưa có hồ sơ khai báo còn hiệu lực (R-07-04-18, NA-31): Id phòng-đơn, Id đơn, giờ Check-in thực (trống thì giờ nhận dự kiến — CR-14).</summary>
/// <param name="ReservationRoomId">Phòng-đơn.</param>
/// <param name="ReservationId">Đơn.</param>
/// <param name="CheckInAt">Giờ Check-in thực, trống thì giờ nhận dự kiến.</param>
public sealed record StayRoomWithoutDeclaration(int ReservationRoomId, int ReservationId, DateTime CheckInAt);

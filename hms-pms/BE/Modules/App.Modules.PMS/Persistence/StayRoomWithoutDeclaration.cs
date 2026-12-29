namespace App.Modules.PMS.Persistence;

/// <summary>Phòng-đơn đang ở chưa nhập khách và chưa có hồ sơ khai báo.</summary>
/// <param name="ReservationRoomId">Phòng-đơn.</param>
/// <param name="ArrivedAt">Giờ đến: giờ nhận thực tế, trống thì giờ nhận (R-07-01-11).</param>
public sealed record StayRoomWithoutDeclaration(int ReservationRoomId, DateTime ArrivedAt);

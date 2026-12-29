namespace App.Modules.PMS.Persistence;

/// <summary>Một khách trong một phòng chưa có hồ sơ khai báo (không họ tên, không số giấy tờ).</summary>
/// <param name="ReservationRoomId">Phòng-đơn.</param>
/// <param name="CustomerId">Khách.</param>
/// <param name="NationalityId">Quốc tịch — chọn cách tính hạn.</param>
/// <param name="ArrivedAt">Giờ đến của phòng: giờ nhận thực tế, trống thì giờ nhận (R-07-01-11) — mốc tính hạn.</param>
public sealed record StayGuestWithoutDeclaration(int ReservationRoomId, int CustomerId, int NationalityId, DateTime ArrivedAt);

namespace App.Modules.PMS.Application;

/// <summary>
/// Lệnh ghi đền bù từ khiếu nại gửi qua <see cref="IFolioCompensationPoster"/> (R-13-02-7…15): <paramref name="ReservationId"/> đơn của khiếu nại · <paramref name="UseReservationRoomId"/> phòng liên quan (phòng-đơn bất kỳ của đơn) ·
/// <paramref name="FolioReservationRoomId"/> Folio chịu ghi (trống = sổ quỹ chung) · <paramref name="Page"/> trang (bill) · <paramref name="Amount"/> số tiền đền bù DƯƠNG nguyên đồng (= <c>Price</c>) · <paramref name="Reason"/> lý do (vào <c>Note</c>) ·
/// <paramref name="ExpectedDate"/> ngày hệ thống giao diện đã thấy.
/// </summary>
/// <param name="ReservationId">Đơn.</param>
/// <param name="UseReservationRoomId">Phòng liên quan.</param>
/// <param name="FolioReservationRoomId">Folio chịu ghi (trống = sổ quỹ chung).</param>
/// <param name="Page">Trang (bill).</param>
/// <param name="Amount">Số tiền đền bù (dương).</param>
/// <param name="Reason">Lý do đền bù.</param>
/// <param name="ExpectedDate">Ngày hệ thống mong đợi.</param>
public sealed record FolioCompensationRequest(int ReservationId, int UseReservationRoomId, int? FolioReservationRoomId, int Page, decimal Amount, string Reason, DateTime ExpectedDate);

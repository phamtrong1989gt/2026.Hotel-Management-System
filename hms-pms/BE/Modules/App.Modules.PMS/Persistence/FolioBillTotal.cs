namespace App.Modules.PMS.Persistence;

/// <summary>Tổng một bill (Folio + trang) tính ra bằng MỘT câu GROUP BY (R-08-01-7): <c>Total</c> có dấu của MỌI giao dịch cùng Folio và trang, kể cả trang 100 (cặp huỷ tự triệt tiêu); <c>Count</c> = số dòng.</summary>
/// <param name="FolioReservationRoomId">Phòng-đơn của Folio; null = sổ quỹ chung.</param>
/// <param name="Page">Trang (bill), 100 = đã huỷ.</param>
/// <param name="Total">Tổng <c>Total</c> có dấu.</param>
/// <param name="Count">Số giao dịch.</param>
public sealed record FolioBillTotal(int? FolioReservationRoomId, int Page, decimal Total, int Count);

namespace App.Modules.PMS.Application;

/// <summary>Một bill (đơn, Folio, trang) mà cổng hoá đơn kiểm (R-09-06-44, 45). <c>FolioReservationRoomId</c> null = sổ quỹ chung (MAIN).</summary>
/// <param name="ReservationId">Đơn.</param>
/// <param name="FolioReservationRoomId">Phòng-đơn của Folio; null = MAIN.</param>
/// <param name="Page">Trang.</param>
public sealed record FolioInvoiceBill(int ReservationId, int? FolioReservationRoomId, int Page);

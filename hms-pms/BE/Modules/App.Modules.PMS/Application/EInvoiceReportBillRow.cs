namespace App.Modules.PMS.Application;

/// <summary>Bill của hoá đơn ở VW-12 (F-09-06 R-09-06-55).</summary>
/// <param name="EInvoiceId">Hoá đơn.</param>
/// <param name="ReservationId">Đơn.</param>
/// <param name="FolioReservationRoomId">Folio (null = MAIN).</param>
/// <param name="Page">Trang.</param>
/// <param name="IsLocked">Bill đang bị khoá bởi hoá đơn.</param>
/// <param name="HotelId">Khách sạn.</param>
public sealed record EInvoiceReportBillRow(int EInvoiceId, int ReservationId, int? FolioReservationRoomId, int Page, bool IsLocked, int HotelId);

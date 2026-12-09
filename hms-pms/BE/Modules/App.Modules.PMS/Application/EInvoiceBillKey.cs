namespace App.Modules.PMS.Application;

/// <summary>Khoá của một bill (MOD-09): (đơn, Folio — trống = sổ quỹ chung, trang) — R-09-01-6.</summary>
/// <param name="ReservationId">Mã đơn.</param>
/// <param name="FolioReservationRoomId">Phòng-đơn chịu ghi nợ; null = sổ quỹ chung.</param>
/// <param name="Page">Trang 1…99.</param>
public readonly record struct EInvoiceBillKey(int ReservationId, int? FolioReservationRoomId, int Page);

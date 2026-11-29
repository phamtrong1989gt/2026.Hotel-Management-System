namespace App.Modules.PMS.Application.Events;

/// <summary>EV-19 — khách trong phòng đổi (F-06-09 R-06-09-37): <see cref="Kind"/> = <c>VAO</c> / <c>ROI</c> / <c>DOI_NO_ID_DOCUMENT</c>; mã phòng-đơn, mã khách, thời điểm; <see cref="NoIdDocument"/> chỉ có ở loại đổi cờ.</summary>
public sealed record ReservationGuestChangedEvent(int HotelId, int ReservationRoomId, int CustomerId, string Kind, DateTime At, bool? NoIdDocument);

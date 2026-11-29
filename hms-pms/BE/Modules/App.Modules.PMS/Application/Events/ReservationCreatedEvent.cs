namespace App.Modules.PMS.Application.Events;

/// <summary>EV-01 — đơn vừa được tạo (F-06-02 R-06-02-30): mã đơn, <c>BookingReference</c>, khoảng ngày (nhận sớm nhất → trả muộn nhất), đối tác, <c>IsHold</c>. Phát bằng <c>IEventPublisher</c> trong giao dịch, trước commit; chưa ai nhận ở đợt 1.</summary>
public sealed record ReservationCreatedEvent(int HotelId, int ReservationId, string BookingReference, DateTime From, DateTime To, int PartnerId, bool IsHold);

namespace App.Modules.PMS.Application.Events;

/// <summary>Một khách trong EV-03; <see cref="ConsentGivenAtCheckIn"/> true khi khách được tick ô đồng ý ở hộp Check-in này (R-06-05-23).</summary>
public sealed record ReservationCheckedInGuest(int CustomerId, bool ConsentGivenAtCheckIn);

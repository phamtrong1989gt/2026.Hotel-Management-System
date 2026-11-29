namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-18 — «đã thêm khách sạn» (R-02-01-33): mang <c>HotelId</c> của khách sạn VỪA tạo và ngày hệ thống bắt đầu (phần ngày theo UTC+7, đã kiểm ≤ hôm nay + 1 và ≥ 2000-01-01 — R-02-01-27…29). MOD-11 nhận ĐỒNG BỘ (<c>NightAuditHotelCreatedHandler</c>) để tạo đúng một dòng <c>TimeSystem</c>
/// (F-11-01 R-11-01-3); MOD-14 nhận không đồng bộ (HOÃN — chưa có bên nhận). Phát bởi <c>HotelService.CreateHotel</c> qua <see cref="IEventPublisher"/>, trong cùng giao dịch K77.
/// </summary>
/// <param name="HotelId">Id khách sạn vừa tạo (&gt; 0).</param>
/// <param name="InitialBusinessDate">Ngày hệ thống bắt đầu (chỉ phần ngày, giờ = 00:00).</param>
public sealed record HotelCreatedEvent(int HotelId, DateTime InitialBusinessDate);

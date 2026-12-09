namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-11 «đã mở lại ngày» (F-11-03 R-11-03-25): phát bằng <c>IEventPublisher</c> SAU KHI TX-08 commit (A-123(1)) — bên nhận lỗi không rollback Mở lại ngày. Mã đối tượng của phong bì là <paramref name="NightAuditLogId"/>.
/// Bên nhận (MOD-10, MOD-09) CHƯA có (A-114 mục 5); outbox chờ A-55.
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="NightAuditLogId">Id dòng Reopen vừa ghi.</param>
/// <param name="ReopenedDate">Ngày được mở lại.</param>
/// <param name="OccurredAt">Thời điểm mở lại (UTC+7).</param>
/// <param name="UserId">Người mở lại ngày.</param>
public sealed record NightAuditReopenedEvent(int HotelId, int NightAuditLogId, DateTime ReopenedDate, DateTime OccurredAt, int UserId);

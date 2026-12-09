namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-10 «đã đóng ngày» (F-11-02 R-11-02-45): phát bằng <c>IEventPublisher</c> SAU KHI TX-08 commit (A-123(1)) — bên nhận lỗi không rollback Đóng ngày. Mã đối tượng của phong bì là <paramref name="NightAuditLogId"/> (để bên nhận sắp thứ tự).
/// Bên nhận (MOD-10 F-10-07 ghi <c>ShiftDayCut</c>, MOD-05, MOD-14) CHƯA có (A-114 mục 5) — bộ phát H3 chỉ ghi log khi không có bên nhận; outbox chờ A-55.
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="NightAuditLogId">Id dòng Close vừa ghi.</param>
/// <param name="ClosedDate">Ngày vừa đóng.</param>
/// <param name="WarningCount">Số cảnh báo ghi nhận (R-11-02-42).</param>
/// <param name="HighWarningCount">Số cảnh báo cao (tính từ <c>CheckSummary</c>).</param>
/// <param name="OccurredAt">Thời điểm đóng ngày (UTC+7).</param>
/// <param name="UserId">Người đóng ngày.</param>
public sealed record NightAuditClosedEvent(int HotelId, int NightAuditLogId, DateTime ClosedDate, int WarningCount, int HighWarningCount, DateTime OccurredAt, int UserId);

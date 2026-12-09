namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-23 «Đóng ngày không thành công» (F-11-02 R-11-02-46, 47): phát SAU khi TX-08 rollback, ngoài giao dịch, mang khách sạn, ngày và MỘT mã nguyên nhân (<c>GHI_LOI</c> · <c>HET_HAN_CHO_KHOA</c> · <c>LOI_KHAC</c>).
/// KHÔNG phát khi bị chặn ở cổng, thiếu lý do, ERR-DAY, ERR-DUP hay lỗi đầu vào. Chưa có bên nhận / outbox (A-55) ⇒ chống trùng theo (khách sạn, ngày, mã) CHƯA làm (GAP — backlog).
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="BusinessDate">Ngày định đóng.</param>
/// <param name="ReasonCode">Mã nguyên nhân.</param>
/// <param name="OccurredAt">Thời điểm (UTC+7).</param>
public sealed record NightAuditCloseFailedEvent(int HotelId, DateTime BusinessDate, string ReasonCode, DateTime OccurredAt);

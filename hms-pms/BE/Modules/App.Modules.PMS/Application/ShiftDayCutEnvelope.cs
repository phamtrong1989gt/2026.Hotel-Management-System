using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phong bì + payload của EV-10 / EV-11 mà MOD-10 dùng để ghi MỘT dòng <see cref="ShiftDayCut"/> (F-10-07 R-10-07-2, DC-10). Dựng bằng <see cref="ShiftDayCutRules.FromClosed"/> / <see cref="ShiftDayCutRules.FromReopened"/>.
/// Trường trống = phong bì thiếu (R-10-07-6): thiếu <see cref="NightAuditLogId"/> / <see cref="CutAt"/> ⇒ không ghi; thiếu <see cref="CutByUserId"/> / <see cref="BusinessDate"/> ⇒ vẫn ghi cột trống.
/// </summary>
/// <param name="EventId">Mã sự kiện (tất định — decisions #23).</param>
/// <param name="HotelId">Khách sạn của phong bì.</param>
/// <param name="NightAuditLogId">Mã dòng nhật ký đóng ngày (mã đối tượng của phong bì).</param>
/// <param name="Action">Close (EV-10) · Reopen (EV-11).</param>
/// <param name="BusinessDate">Ngày kinh doanh trong payload.</param>
/// <param name="CutAt">Thời điểm của phong bì (UTC+7).</param>
/// <param name="CutByUserId">Người thực hiện của phong bì.</param>
public sealed record ShiftDayCutEnvelope(string EventId, int HotelId, int? NightAuditLogId, ENightAuditAction Action, DateTime? BusinessDate, DateTime? CutAt, int? CutByUserId);

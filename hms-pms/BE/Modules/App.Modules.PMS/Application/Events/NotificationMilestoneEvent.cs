namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-17 — tới mốc nhắc (F-14-05 R-14-05-13): MOD-14 phát ở bước quét và tự nhận (A-55 chưa có outbox ⇒ trong tiến trình). Mang quy tắc, loại mốc, ngày mục tiêu, mã đối tượng (đơn với CHECKIN_REMINDER /
/// CHECKOUT_REMINDER / HOLD_UNTIL; khách với BIRTHDAY_GREETING) và thời điểm tới mốc (UTC+7). Module khác có thể nhận cùng sự kiện, lọc theo loại mốc (EP-13).
/// </summary>
/// <param name="EventId">Mã sự kiện (duy nhất).</param>
/// <param name="HotelId">Khách sạn đang quét.</param>
/// <param name="RuleId">Quy tắc.</param>
/// <param name="MilestoneType">Loại mốc (TriggerCode của quy tắc).</param>
/// <param name="TargetDate">Ngày mục tiêu.</param>
/// <param name="ObjectId">Mã đối tượng.</param>
/// <param name="OccurredAt">Thời điểm tới mốc.</param>
public sealed record NotificationMilestoneEvent(string EventId, int HotelId, int RuleId, string MilestoneType, DateTime TargetDate, int ObjectId, DateTime OccurredAt);

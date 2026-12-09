namespace App.Modules.PMS.Application;

/// <summary>Một cảnh báo vận hành nội bộ cần ghi (F-14-06 R-14-06-3…17): khách sạn, loại, phạm vi khoá (R-14-04-10), sự kiện gốc, giá trị biến, cờ cao, đơn (HOLD_UNTIL), cờ thiếu dữ liệu.</summary>
/// <param name="HotelId">Khách sạn của phong bì.</param>
/// <param name="TriggerCode">Loại cảnh báo.</param>
/// <param name="Scope">Phạm vi của DedupKey.</param>
/// <param name="SourceEventId">Mã sự kiện gốc (≤ 50).</param>
/// <param name="Values">Giá trị biến.</param>
/// <param name="IsHighAlert">Cảnh báo cao (EV-10).</param>
/// <param name="ReservationId">Đơn (HOLD_UNTIL).</param>
/// <param name="IsDataUnreadable">Không đọc được dữ liệu để dựng.</param>
public sealed record NotificationAlertRequest(int HotelId, string TriggerCode, string Scope, string SourceEventId, IReadOnlyDictionary<string, string?> Values, bool IsHighAlert = false, int? ReservationId = null, bool IsDataUnreadable = false);

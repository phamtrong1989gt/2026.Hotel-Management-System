namespace App.Modules.PMS.Application;

/// <summary>Lệnh ghi phí huỷ mà MOD-06 truyền cho Folio (F-06-08 R-06-08-10, R-06-08-13, R-06-08-14, R-06-08-18).</summary>
/// <param name="ReservationId">Id đơn.</param>
/// <param name="ReservationRoomId">Phòng-đơn bị huỷ (phòng phát sinh của giao dịch).</param>
/// <param name="FeeAmount">Phí huỷ — số nguyên đồng 1…9.999.999.999.999 (đã gồm thuế phí, dịch vụ IsNET).</param>
/// <param name="FolioReservationRoomId">Folio chịu ghi; trống = sổ quỹ chung.</param>
/// <param name="Page">Trang (bill) đích 1…CF-08, không trang 100.</param>
/// <param name="ExpectedDate">Ngày hệ thống lúc mở hộp (bắt buộc; thiếu ⇒ <c>ERR-INPUT</c>, lệch ⇒ <c>ERR-DAY</c>).</param>
/// <param name="RequestId">Mã chống gửi trùng RIÊNG của ý định ghi phí (khác mã của lệnh Huỷ).</param>
public sealed record FolioCancelFeeRequest(int ReservationId, int ReservationRoomId, decimal? FeeAmount, int? FolioReservationRoomId, int? Page, DateTime? ExpectedDate, string? RequestId);

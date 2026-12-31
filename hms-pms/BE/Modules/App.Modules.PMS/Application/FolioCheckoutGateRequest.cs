namespace App.Modules.PMS.Application;

/// <summary>Ngữ cảnh GATE-03 (Check-out) do MOD-06 truyền (F-08-09 R-08-09-13, 28, 36).</summary>
/// <param name="ReservationId">Id đơn.</param>
/// <param name="ReservationRoomId">Id phòng-đơn Check-out.</param>
/// <param name="CheckoutDate">Ngày trả sau khi cắt (XF-10 bước 2); trống = ngày trả của phòng-đơn.</param>
/// <param name="SameDayCheckout">Ra trong ngày nhận phòng (0 đêm): mọi đêm đủ, hệ thống không tự tính tiền phòng.</param>
/// <param name="ActualCheckoutTime">Giờ rời thực (UTC+7) để kiểm cảnh báo về muộn; trống = bỏ kiểm cảnh báo.</param>
/// <param name="SystemDate">Ngày hệ thống của khách sạn: chưa tới ngày trả thì không nhắc phụ phí về muộn; trống = lấy ngày của <paramref name="ActualCheckoutTime"/>.</param>
public sealed record FolioCheckoutGateRequest(int ReservationId, int ReservationRoomId, DateTime? CheckoutDate = null, bool SameDayCheckout = false, DateTime? ActualCheckoutTime = null,
    DateTime? SystemDate = null);

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Ô «Tiền của đơn» ở dải đầu hộp chi tiết đơn (GET GetMoneySummary/{reservationId} — B3; quyền Detail, UI-06-01-13 dev chốt 2026-12-03). Đọc VW-06 / VW-05 trong tiến trình, KHÔNG dựng thẻ Folio.
/// Mọi số là VND. Số dư KHÔNG phải «tổng − đã thu» (R-08-01-7).
/// </summary>
public class ReservationMoneySummaryDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Tiền phòng dự kiến = Σ giá các đêm HIỆU LỰC của phòng-đơn Booked / Checkin / Checkout (thuê ngày; phòng-đơn Huỷ / NoShow và thuê giờ không tính) [AI-PROPOSED decisions #89].</summary>
    public decimal RoomPlanned { get; set; }

    /// <summary>Tiền phòng đã ghi Folio = Σ Total mã gán ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT (= «Tổng tiền phòng» của Folio, R-08-01-13).</summary>
    public decimal RoomPosted { get; set; }

    /// <summary>Tiền phòng CHƯA ghi = Σ giá đêm hiệu lực chưa có tiền phòng của phòng-đơn Booked / Checkin (thuê ngày).</summary>
    public decimal RoomNotPosted { get; set; }

    /// <summary>Đơn có phòng-đơn thuê giờ còn tính tiền (tiền giờ chỉ biết khi Check-out — không nằm trong <see cref="RoomPlanned"/>).</summary>
    public bool HasHourlyRooms { get; set; }

    /// <summary>Đã thu ròng = cọc + thanh toán + công nợ đối tác − hoàn tiền (= «Tổng thanh toán» của Folio, R-08-01-13).</summary>
    public decimal PaidNet { get; set; }

    /// <summary>Tổng đặt cọc hiệu lực (PaymentKind 1).</summary>
    public decimal DepositTotal { get; set; }

    /// <summary>Tổng thanh toán hiệu lực (PaymentKind 0).</summary>
    public decimal PaymentTotal { get; set; }

    /// <summary>Tổng hoàn tiền hiệu lực (PaymentKind 2, số dương).</summary>
    public decimal RefundTotal { get; set; }

    /// <summary>Tổng công nợ đối tác hiệu lực (PaymentKind 3).</summary>
    public decimal PartnerDebtTotal { get; set; }

    /// <summary>Số dư Folio của đơn (VW-06 <c>Balance</c>): dương = khách còn nợ, âm = khách đang dư tiền, 0 = sạch.</summary>
    public decimal Balance { get; set; }

    /// <summary>Còn phải thu nếu ghi hết tiền phòng dự kiến = <see cref="Balance"/> + <see cref="RoomNotPosted"/> (chưa gồm dịch vụ / tiền giờ chưa ghi) [AI-PROPOSED decisions #89].</summary>
    public decimal ExpectedToCollect { get; set; }

    /// <summary>Ngày hệ thống lúc đọc.</summary>
    public DateTime? SystemDate { get; set; }
}

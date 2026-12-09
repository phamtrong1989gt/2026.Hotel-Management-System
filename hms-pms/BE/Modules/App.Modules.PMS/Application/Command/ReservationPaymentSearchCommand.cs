namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Truy vấn tab Thanh toán CHỈ XEM của hộp chi tiết đơn (GET SearchPayments; quyền Detail — UI-06-01-13 dev chốt 2026-12-03; R-06-01-27, R-08-01-3): giao dịch <c>Nature</c> 1 của MỌI Folio của đơn qua VW-05.
/// </summary>
public class ReservationPaymentSearchCommand
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Lọc MỘT loại (0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác); trống = mọi loại.</summary>
    public byte? Kind { get; set; }

    /// <summary>Kèm giao dịch đã huỷ (trang 100); trống = true (công tắc mặc định bật).</summary>
    public bool? IncludeCancelled { get; set; }

    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Cỡ trang: 20 / 50 / 100 / 200 (0 = 200 — ≤ 200 dòng không cần phân trang).</summary>
    public int PageSize { get; set; }
}

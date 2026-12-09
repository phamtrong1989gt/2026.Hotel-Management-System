namespace App.Modules.PMS.Application.DTO;

/// <summary>Trang tab Thanh toán CHỈ XEM (GET SearchPayments — B4): dòng + tổng theo loại (giao dịch hiệu lực, KHÔNG theo bộ lọc) + đã thu ròng.</summary>
public class ReservationPaymentListDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Dòng của trang (ngày hệ thống giảm dần rồi Id giảm dần).</summary>
    public List<ReservationPaymentDTO> Items { get; set; } = [];

    /// <summary>Tổng số dòng khớp bộ lọc.</summary>
    public int Total { get; set; }

    /// <summary>Trang hiện tại.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }

    /// <summary>Tổng theo loại 0..3 (đủ bốn phần tử) — bốn thẻ số đầu tab.</summary>
    public List<ReservationPaymentKindTotalDTO> TotalsByKind { get; set; } = [];

    /// <summary>Đã thu ròng = cọc + thanh toán + công nợ − hoàn (thẻ thứ năm; khớp ô «Đã thu» của dải đầu).</summary>
    public decimal PaidNet { get; set; }
}

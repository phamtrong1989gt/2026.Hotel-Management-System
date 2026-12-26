namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng bill của đơn (R-08-01-9, VW-22): mỗi bill có giao dịch một dòng — Folio, trang, tổng Revenue, tổng thanh toán, số dư, số giao dịch, có hoặc chưa có thông tin khách.</summary>
public class FolioBillDTO
{
    /// <summary>Phòng-đơn của Folio; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Mã Folio hiện ở bảng: MAIN hoặc Id phòng-đơn.</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Trang (bill).</summary>
    public int Page { get; set; }

    /// <summary>Tổng <c>Total</c> Revenue.</summary>
    public decimal RevenueTotal { get; set; }

    /// <summary>Tổng thanh toán (số âm của tổng <c>Total</c> Payment).</summary>
    public decimal PaymentTotal { get; set; }

    /// <summary>Số dư bill (= tổng <c>Total</c>).</summary>
    public decimal Balance { get; set; }

    /// <summary>
    /// Trần HOÀN TIỀN của bill (A-232, R-08-03-13) = số nhỏ hơn giữa số khách đang thừa và tiền thật đã thu ròng (Thanh toán + Đặt cọc − Hoàn tiền, KHÔNG công nợ đối tác); không âm; bill không thừa hoặc trang 100 ⇒ 0.
    /// Hộp Hoàn tiền dùng đúng số này (báo vượt trần, nút «Tính số dư về 0»), KHÔNG tự tính từ số dư. Cùng một hàm <c>FolioRules.MoneyOf</c> với cửa kiểm máy chủ.
    /// </summary>
    public decimal RefundableMax { get; set; }

    /// <summary>Số giao dịch hiệu lực.</summary>
    public int Count { get; set; }

    /// <summary>Bill đã có thông tin khách.</summary>
    public bool HasInfo { get; set; }

    /// <summary>Folio của bill đã đóng sổ (R-08-01-38) — hộp thanh toán các bill còn số dư không liệt kê (R-08-03-28).</summary>
    public bool IsFolioClosed { get; set; }

    /// <summary>Bill có ít nhất một giao dịch đặt cọc hiệu lực (VW-22, R-08-09-26) — để biết bill của cọc (DC-17) mà không suy từ dấu số dư.</summary>
    public bool HasDeposit { get; set; }
}

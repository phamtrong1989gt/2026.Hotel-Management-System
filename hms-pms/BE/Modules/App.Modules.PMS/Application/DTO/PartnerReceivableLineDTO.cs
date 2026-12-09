namespace App.Modules.PMS.Application.DTO;

/// <summary>Phần còn nợ của một giao dịch Receivable gốc (M2 tab «Giao dịch công nợ», M3 lưới phân bổ — R-08-11-11, R-08-11-14).</summary>
public class PartnerReceivableLineDTO
{
    /// <summary>Giao dịch Receivable gốc.</summary>
    public int TransactionId { get; set; }

    /// <summary>Đơn chứa giao dịch.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng của đơn.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Ngày ghi nợ.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Tuổi nợ (ngày).</summary>
    public int AgeDays { get; set; }

    /// <summary>Số tiền (giá trị tuyệt đối của <c>Total</c>).</summary>
    public decimal Amount { get; set; }

    /// <summary>Phần đã đảo dấu.</summary>
    public decimal ReversedAmount { get; set; }

    /// <summary>Đã phân bổ (phiếu thu chưa bị đảo).</summary>
    public decimal AllocatedAmount { get; set; }

    /// <summary>Còn nợ.</summary>
    public decimal Outstanding { get; set; }
}

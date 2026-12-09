namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng phân bổ của phiếu (M6 bảng «Phân bổ»).</summary>
public class PartnerReceiptAllocationLineDTO
{
    /// <summary>Giao dịch Receivable được phân bổ.</summary>
    public int TransactionId { get; set; }

    /// <summary>Đơn chứa giao dịch.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng của đơn.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Ngày ghi nợ của giao dịch.</summary>
    public DateTime? DateSystem { get; set; }

    /// <summary>Số phân bổ.</summary>
    public decimal Amount { get; set; }
}

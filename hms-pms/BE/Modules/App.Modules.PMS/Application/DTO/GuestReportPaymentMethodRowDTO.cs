namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng bảng tổng theo hình thức thanh toán (R-15-18-23…25) — số đối của tổng Total theo PaymentKind.</summary>
public class GuestReportPaymentMethodRowDTO
{
    /// <summary>Dịch vụ (null ở hàng Tổng cộng).</summary>
    public int? ServiceId { get; set; }

    /// <summary>Tên hình thức.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Tiền mặt (IsCash đã chép); null ở hàng Tổng.</summary>
    public bool? IsCash { get; set; }

    /// <summary>Thanh toán.</summary>
    public decimal Payment { get; set; }

    /// <summary>Đặt cọc.</summary>
    public decimal Deposit { get; set; }

    /// <summary>Hoàn tiền (âm).</summary>
    public decimal Refund { get; set; }

    /// <summary>Ghi công nợ.</summary>
    public decimal Receivable { get; set; }

    /// <summary>Thực thu = Thanh toán + Đặt cọc + Hoàn tiền (không gồm phiếu thu công nợ đối tác).</summary>
    public decimal NetReceived { get; set; }
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tổng giao dịch hiệu lực của MỘT loại thanh toán (thẻ số tab Thanh toán).</summary>
public class ReservationPaymentKindTotalDTO
{
    /// <summary>PaymentKind 0..3.</summary>
    public byte Kind { get; set; }

    /// <summary>Tổng số tiền dương theo loại.</summary>
    public decimal Amount { get; set; }

    /// <summary>Số giao dịch hiệu lực.</summary>
    public int Count { get; set; }
}

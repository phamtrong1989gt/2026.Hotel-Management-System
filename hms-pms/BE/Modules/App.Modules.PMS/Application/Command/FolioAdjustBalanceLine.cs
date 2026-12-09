namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng CÂN của bill điều chỉnh (R-08-08-16, 17): <see cref="Kind"/> 0 thanh toán · 2 hoàn tiền · 3 công nợ đối tác; số tiền DƯƠNG (máy chủ gán dấu); có thể chia nhiều dòng cho cùng bill.</summary>
public class FolioAdjustBalanceLine
{
    /// <summary>Trang (bill) được cân; trống = trang của lệnh.</summary>
    public int? Page { get; set; }

    /// <summary>0 Payment · 2 Refund · 3 Receivable.</summary>
    public byte? Kind { get; set; }

    /// <summary>Dịch vụ phương thức.</summary>
    public int? ServiceId { get; set; }

    /// <summary>Số tiền dương, nguyên đồng.</summary>
    public decimal? Amount { get; set; }

    /// <summary>Mã tham chiếu (bắt buộc khi dịch vụ RequirePaymentRef; 1..50).</summary>
    public string? PaymentRef { get; set; }
}

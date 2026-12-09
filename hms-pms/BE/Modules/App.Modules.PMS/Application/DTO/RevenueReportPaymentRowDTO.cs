namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối (c) Thanh toán của M7 (R-15-08-14): mỗi dịch vụ thanh toán một dòng.</summary>
public class RevenueReportPaymentRowDTO
{
    /// <summary>Dịch vụ thanh toán (hoặc «Thu công nợ đối tác» / «Tổng»).</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Dịch vụ.</summary>
    public int? ServiceId { get; set; }

    /// <summary>Thanh toán / Đặt cọc / Hoàn tiền / Ghi công nợ đối tác.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Tiền mặt.</summary>
    public bool IsCash { get; set; }

    /// <summary>Số tiền ròng = SỐ ĐỐI của Σ Total.</summary>
    public decimal NetAmount { get; set; }
}

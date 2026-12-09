namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng lệch Tổng cộng ≠ thuần + phí + thuế (R-15-17-20): KHÔNG chặn, hiện ở dải cảnh báo (≤ 20).</summary>
public class GuestReportMismatchDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int TransactionId { get; set; }

    /// <summary>Ngày.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Tên dịch vụ đã chép.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Số lệch (đồng).</summary>
    public decimal Amount { get; set; }
}

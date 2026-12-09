namespace App.Modules.PMS.Application.DTO;

/// <summary>Tổng Số tiền (dấu lưu) theo nhóm của TOÀN bộ giao dịch của đơn (R-15-19-27, 36).</summary>
public class GuestReportOrderGroupDTO
{
    /// <summary>Nhóm.</summary>
    public string Group { get; set; } = string.Empty;

    /// <summary>Tổng Số tiền (dấu lưu).</summary>
    public decimal Total { get; set; }

    /// <summary>Số giao dịch.</summary>
    public int Count { get; set; }
}

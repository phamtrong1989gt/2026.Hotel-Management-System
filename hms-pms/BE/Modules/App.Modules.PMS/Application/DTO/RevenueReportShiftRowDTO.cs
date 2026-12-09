namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối (d) Thanh toán theo ca của M7 (R-15-08-15): số dương, chiều ở tên cột.</summary>
public class RevenueReportShiftRowDTO
{
    /// <summary>Ca (null = «Không gắn ca»).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Tiền mặt thu.</summary>
    public decimal CashIn { get; set; }

    /// <summary>Tiền mặt chi.</summary>
    public decimal CashOut { get; set; }

    /// <summary>Không tiền mặt thu.</summary>
    public decimal NonCashIn { get; set; }

    /// <summary>Không tiền mặt chi.</summary>
    public decimal NonCashOut { get; set; }

    /// <summary>Sửa sổ không có tiền thật.</summary>
    public decimal NoRealCash { get; set; }

    /// <summary>Số giao dịch.</summary>
    public int TransactionCount { get; set; }
}

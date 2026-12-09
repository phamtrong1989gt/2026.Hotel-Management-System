namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill MAIN bị chạm bởi lần Điều chỉnh sau Check-out (R-08-08-16, 30): số dư trước, tổng S của dòng điều chỉnh, dòng cân gợi ý và số dư sau.</summary>
public class FolioAdjustBillDTO
{
    /// <summary>Trang (bill) của sổ quỹ chung.</summary>
    public int Page { get; set; }

    /// <summary>Số dư hiện tại (trước lệnh).</summary>
    public decimal BalanceBefore { get; set; }

    /// <summary>Tổng Total có dấu của dòng điều chỉnh / bổ sung / đảo dấu ghi vào bill.</summary>
    public decimal Sum { get; set; }

    /// <summary>Tổng dòng cân đã nhập (có dấu).</summary>
    public decimal BalancingTotal { get; set; }

    /// <summary>Gợi ý loại dòng cân: 0 Payment (hoặc 3 Receivable khi đơn có đối tác khác Khách lẻ) khi S &gt; 0 · 2 Refund khi S &lt; 0 · null khi S = 0.</summary>
    public byte? SuggestedKind { get; set; }

    /// <summary>Số tiền dòng cân cần nhập (|S|).</summary>
    public decimal SuggestedAmount { get; set; }

    /// <summary>Số dư sau điều chỉnh (phải bằng 0 để ghi).</summary>
    public decimal BalanceAfter { get; set; }
}

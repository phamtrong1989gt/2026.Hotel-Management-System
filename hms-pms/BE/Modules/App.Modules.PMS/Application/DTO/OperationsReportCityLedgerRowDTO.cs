namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đối tác còn công nợ (City Ledger — R-15-05-36); hàng Tổng: Label + các tổng tiền.</summary>
public class OperationsReportCityLedgerRowDTO
{
    /// <summary>Nhãn hàng Tổng.</summary>
    public string? Label { get; set; }

    /// <summary>Id đối tác.</summary>
    public int PartnerId { get; set; }

    /// <summary>Đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Nhóm nguồn khách.</summary>
    public string PartnerGroupName { get; set; } = string.Empty;

    /// <summary>Số đơn có phần còn nợ > 0.</summary>
    public int ReservationCount { get; set; }

    /// <summary>Số giao dịch Receivable còn nợ > 0.</summary>
    public int TransactionCount { get; set; }

    /// <summary>Công nợ phải thu (VW-20).</summary>
    public decimal Debt { get; set; }

    /// <summary>Tuổi nợ 0–30 ngày.</summary>
    public decimal Age0To30 { get; set; }

    /// <summary>Tuổi nợ 31–60 ngày.</summary>
    public decimal Age31To60 { get; set; }

    /// <summary>Tuổi nợ 61–90 ngày.</summary>
    public decimal Age61To90 { get; set; }

    /// <summary>Tuổi nợ trên 90 ngày.</summary>
    public decimal AgeOver90 { get; set; }

    /// <summary>Dư chưa phân bổ.</summary>
    public decimal Unallocated { get; set; }

    /// <summary>Ngày công nợ cũ nhất.</summary>
    public DateTime? OldestDate { get; set; }

    /// <summary>Ngày công nợ gần nhất.</summary>
    public DateTime? LatestDate { get; set; }
}

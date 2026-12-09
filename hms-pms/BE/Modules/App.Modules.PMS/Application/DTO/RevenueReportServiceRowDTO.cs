namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng Doanh thu theo nhóm dịch vụ (F-15-04) — dòng loại dịch vụ (Level 0) hoặc dịch vụ (Level 1), có thể chia theo ngày; cũng là khối (b) của M7.</summary>
public class RevenueReportServiceRowDTO
{
    /// <summary>Tên loại dịch vụ / dịch vụ hoặc «Tổng».</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>0 loại dịch vụ · 1 dịch vụ.</summary>
    public int Level { get; set; }

    /// <summary>Loại dịch vụ.</summary>
    public int? ServiceTypeId { get; set; }

    /// <summary>Mã loại dịch vụ.</summary>
    public string? ServiceTypeCode { get; set; }

    /// <summary>Dịch vụ (dòng Level 1).</summary>
    public int? ServiceId { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string? ServiceCode { get; set; }

    /// <summary>Ngày (khi Chia theo ngày).</summary>
    public DateTime? Date { get; set; }

    /// <summary>Số lượng (chỉ dòng dịch vụ).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Doanh thu thuần (Σ TotalFirstTax).</summary>
    public decimal NetAmount { get; set; }

    /// <summary>Phí dịch vụ (Σ TotalService).</summary>
    public decimal ServiceCharge { get; set; }

    /// <summary>Thuế (Σ TotalTax).</summary>
    public decimal Tax { get; set; }

    /// <summary>Tổng cộng (Σ Total) — số chính.</summary>
    public decimal Total { get; set; }

    /// <summary>Tỷ trọng % (null ⇒ «-»).</summary>
    public decimal? SharePercent { get; set; }

    /// <summary>Lệch = Tổng cộng − ba khoản (≠ 0 ⇒ nhãn «Lệch n đồng»).</summary>
    public decimal Mismatch { get; set; }

    /// <summary>Số giao dịch (0 + Tổng cộng 0 ⇒ khoá chi tiết).</summary>
    public int TransactionCount { get; set; }
}

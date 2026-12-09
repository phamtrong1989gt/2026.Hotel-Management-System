namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng đã tính của lần Điều chỉnh sau Check-out (M21): dạng, gốc, dịch vụ, số lượng và bốn thành phần tiền do máy chủ tính (R-08-08-24, 30).</summary>
public class FolioAdjustLineDTO
{
    /// <summary>edit · add · reverse · balance.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Thứ tự dòng trong lệnh (0-based; dòng cân đánh số tiếp sau).</summary>
    public int Index { get; set; }

    /// <summary>Giao dịch gốc (edit, reverse).</summary>
    public int? RootId { get; set; }

    /// <summary>Dịch vụ.</summary>
    public int ServiceId { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Trang (bill MAIN).</summary>
    public int Page { get; set; }

    /// <summary>Số lượng có dấu.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá.</summary>
    public decimal Price { get; set; }

    /// <summary>Trước thuế.</summary>
    public decimal TotalFirstTax { get; set; }

    /// <summary>Phí phục vụ.</summary>
    public decimal TotalService { get; set; }

    /// <summary>Thuế.</summary>
    public decimal TotalTax { get; set; }

    /// <summary>Thuế suất (%) của dòng (snapshot) — khối tiền giống bill (dev 2026-12-03).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Phí phục vụ (%) của dòng (snapshot).</summary>
    public decimal ServiceRate { get; set; }

    /// <summary>Thành tiền có dấu.</summary>
    public decimal Total { get; set; }

    /// <summary>Giao dịch đã ghi (sau khi ghi).</summary>
    public int? TransactionId { get; set; }
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Báo cáo kiểm soát nội bộ (F-15-12): hai phần phân trang RIÊNG + hàng Tổng mỗi phần (R-15-12-30).</summary>
public class OperationsReportInternalControlDTO
{
    /// <summary>Đầu báo cáo.</summary>
    public OperationsReportHeaderDTO Header { get; set; } = new();

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Trang phần Đền bù và điều chỉnh.</summary>
    public List<OperationsReportInternalControlRowDTO> Rows { get; set; } = [];

    /// <summary>Hàng Tổng phần Đền bù và điều chỉnh.</summary>
    public OperationsReportInternalControlRowDTO Total { get; set; } = new();

    /// <summary>Tổng số dòng phần Đền bù và điều chỉnh.</summary>
    public int TotalRows { get; set; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Trang phần Điều chỉnh kiểm kê.</summary>
    public List<OperationsReportInternalStockRowDTO> StockRows { get; set; } = [];

    /// <summary>Hàng Tổng phần Điều chỉnh kiểm kê.</summary>
    public OperationsReportInternalStockRowDTO StockTotal { get; set; } = new();

    /// <summary>Tổng số dòng phần Điều chỉnh kiểm kê.</summary>
    public int StockTotalRows { get; set; }

    /// <summary>Trang phần Điều chỉnh kiểm kê.</summary>
    public int StockPageIndex { get; set; }

    /// <summary>Cỡ trang phần Điều chỉnh kiểm kê.</summary>
    public int StockPageSize { get; set; }

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Chú thích (R-15-12-15).</summary>
    public List<string> Notes { get; set; } = [];
}

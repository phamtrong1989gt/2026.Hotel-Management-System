namespace App.Modules.PMS.Application.DTO;

/// <summary>Một trang báo cáo dạng bảng + hàng Tổng trên TOÀN kết quả (R-15-05-39) + chú thích.</summary>
public class OperationsReportPageDTO<TRow> where TRow : class
{
    /// <summary>Đầu báo cáo.</summary>
    public OperationsReportHeaderDTO Header { get; set; } = new();

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Dòng của trang (Xuất / In: mọi dòng).</summary>
    public List<TRow> Rows { get; set; } = [];

    /// <summary>Hàng Tổng (null khi báo cáo không có hàng Tổng — R-15-09-19).</summary>
    public TRow? Total { get; set; }

    /// <summary>Tổng số dòng khớp bộ lọc.</summary>
    public int TotalRows { get; set; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Chú thích / cảnh báo của lần chạy (vd Đến ngày sau D, ngưỡng theo sản phẩm).</summary>
    public List<string> Notes { get; set; } = [];
}

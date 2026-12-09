namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả một báo cáo dạng bảng: đầu báo cáo + dòng của TRANG + hàng Tổng trên TOÀN kết quả + tổng số dòng (R-15-14-29).</summary>
public class GuestReportPageDTO<TRow> where TRow : class
{
    /// <summary>Đầu báo cáo.</summary>
    public GuestReportHeaderDTO Header { get; set; } = new();

    /// <summary>Dòng của trang (mọi dòng khi Xuất / In).</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<TRow> Rows { get; set; } = [];

    /// <summary>Hàng Tổng (null khi lật trang — giao diện giữ hàng Tổng của lần gọi đầu).</summary>
    public TRow? Total { get; set; }

    /// <summary>Tổng số dòng khớp.</summary>
    public int TotalRows { get; set; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }

    /// <summary>Khoảng có ngày hệ thống D (hàng Tổng có chú thích Tạm tính).</summary>
    public bool HasSystemDay { get; set; }
}

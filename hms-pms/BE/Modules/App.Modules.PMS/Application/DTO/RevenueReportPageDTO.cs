namespace App.Modules.PMS.Application.DTO;

/// <summary>Một trang báo cáo dạng bảng + hàng Tổng trên TOÀN kết quả (R-15-01-27) + cờ chú thích (Tạm tính, ngày mở lại, chưa cấu hình ROOM_DAY, lệch dữ liệu gốc).</summary>
public class RevenueReportPageDTO<TRow> where TRow : class
{
    /// <summary>Đầu báo cáo.</summary>
    public RevenueReportHeaderDTO Header { get; set; } = new();

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Dòng của trang (Xuất / In: mọi dòng).</summary>
    public List<TRow> Rows { get; set; } = [];

    /// <summary>Hàng Tổng.</summary>
    public TRow? Total { get; set; }

    /// <summary>Tổng số dòng khớp bộ lọc.</summary>
    public int TotalRows { get; set; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }

    /// <summary>Khoảng có ngày D chưa đóng (chú thích Tạm tính).</summary>
    public bool HasSystemDay { get; set; }

    /// <summary>Khoảng có ngày đã mở lại chưa đóng lại.</summary>
    public bool HasReopenedDay { get; set; }

    /// <summary>Cảnh báo «Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày» (R-15-02-28).</summary>
    public bool RoomDayNotConfigured { get; set; }

    /// <summary>Tổng số nhóm lệch dữ liệu gốc.</summary>
    public int MismatchCount { get; set; }

    // R88-OK: dải cảnh báo tính toán
    /// <summary>Tối đa 20 nhóm lệch.</summary>
    public List<RevenueReportMismatchDTO> Mismatches { get; set; } = [];
}

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc khoảng ngày chung (F-15-14; lớp cha của các báo cáo theo khoảng) — R-15-14-6, 7.</summary>
public class GuestReportRangeQuery : GuestReportPagedQuery
{
    /// <summary>Từ ngày (tính cả hai đầu).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (≤ ngày hệ thống D; tối đa 366 ngày).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Cách xem: F-15-14 0 Theo quốc tịch / 1 Theo hạng khách; F-15-15 0 Theo loại phòng / 1 Theo nhóm nguồn khách (ngoài 0, 1 ⇒ PARAM_INVALID).</summary>
    public int ViewMode { get; set; }
}

namespace App.Modules.PMS.Application.Command;

/// <summary>Hộp chi tiết giao dịch của một dòng (F-15-04 M6; R-15-04-29…33): khoảng ngày + MỘT trong loại dịch vụ / dịch vụ (+ ngày khi chia theo ngày).</summary>
public class RevenueReportServiceDetailQuery : RevenueReportPagedQuery
{
    /// <summary>Từ ngày của lần Xem.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày của lần Xem.</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Loại dịch vụ của dòng nhóm.</summary>
    public int? ServiceTypeId { get; set; }

    /// <summary>Dịch vụ của dòng dịch vụ (ưu tiên khi có).</summary>
    public int? ServiceId { get; set; }

    /// <summary>Ngày của dòng khi bật Chia theo ngày.</summary>
    public DateTime? Date { get; set; }

    /// <summary>Mốc đọc của lần Xem M5 (Header.ReadMark) — chi tiết chỉ lấy giao dịch có Id ≤ mốc (0 &lt; mốc ≤ mốc hiện tại); trống ⇒ mốc hiện tại.</summary>
    public int? ReadMark { get; set; }
}

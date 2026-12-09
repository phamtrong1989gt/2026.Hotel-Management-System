namespace App.Modules.PMS.Application.Command;

/// <summary>Bảng giao dịch của báo cáo Night Audit (F-15-08; R-15-08-22, 25, 26): lật trang cùng ReadMark của lần Xem.</summary>
public class RevenueReportNightAuditTransactionQuery : RevenueReportPagedQuery
{
    /// <summary>Ngày kinh doanh đã đóng.</summary>
    public DateTime? Date { get; set; }

    /// <summary>Mốc đọc của lần Xem (Id giao dịch lớn nhất); trống ⇒ không giới hạn.</summary>
    public int? ReadMark { get; set; }
}

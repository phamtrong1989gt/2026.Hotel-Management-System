namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn xem trước / đổi trang Vướng của Sửa ngày hệ thống (GET PreviewSetDate · SetDateIssues; F-11-05 R-11-05-11, 17): bộ lọc / trang như <see cref="NightAuditIssueQuery"/> + ngày mới N đang chọn.</summary>
public class NightAuditSetDateQuery : NightAuditIssueQuery
{
    /// <summary>Ngày mới N (trống ⇒ chỉ phần đầu màn, không chạy cổng).</summary>
    public DateTime? NewDate { get; set; }
}

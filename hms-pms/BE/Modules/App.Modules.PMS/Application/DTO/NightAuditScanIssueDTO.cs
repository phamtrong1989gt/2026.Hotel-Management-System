namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng vướng của lượt rà soát (R-11-06-17): dòng vướng của cổng (<see cref="NightAuditIssueDTO"/>) cộng ngày D (trống với kiểm «Hiện tại»).</summary>
public class NightAuditScanIssueDTO : NightAuditIssueDTO
{
    /// <summary>Ngày D.</summary>
    public DateTime? Date { get; set; }
}

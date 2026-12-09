namespace App.Modules.PMS.Application.DTO;

/// <summary>Đầu hộp + KPI của hộp công nợ một đối tác (M2): như dòng M1 kèm ngày hệ thống và cờ thu được (R-08-11-4, R-08-11-41).</summary>
public class PartnerDebtSummaryDTO : PartnerDebtItemDTO
{
    /// <summary>Ngày hệ thống hiện tại (D của mọi số trên hộp).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Nút «Thu công nợ» bật được: đối tác không mặc định và công nợ còn lại &gt; 0 (R-08-11-41).</summary>
    public bool CanReceive { get; set; }
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng Doanh thu và số đêm theo nguồn khách (F-15-13): dòng nhóm (Level 0) hoặc đối tác (Level 1) (R-15-13-8, 16…18).</summary>
public class RevenueReportSourceRowDTO
{
    /// <summary>Tên nhóm / đối tác, «Chưa xếp nhóm» hoặc «Tổng».</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>0 nhóm · 1 đối tác.</summary>
    public int Level { get; set; }

    /// <summary>Nhóm (null = Chưa xếp nhóm).</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Đối tác (dòng Level 1).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Dòng «Chưa xếp nhóm».</summary>
    public bool Ungrouped { get; set; }

    /// <summary>Doanh thu (Σ Total Revenue).</summary>
    public decimal Revenue { get; set; }

    /// <summary>Số đêm phòng.</summary>
    public int Nights { get; set; }

    /// <summary>Tỷ trọng doanh thu %.</summary>
    public decimal? RevenuePercent { get; set; }

    /// <summary>Tỷ trọng số đêm %.</summary>
    public decimal? NightsPercent { get; set; }
}

namespace App.Modules.PMS.Domain;

/// <summary>Báo cáo của lệnh Xuất / In (MOD-15, module #46 — A-124). KHÔNG lưu CSDL; FE gắn nhãn bằng i18n.</summary>
public enum ERevenueReportKind : byte
{
    /// <summary>F-15-01 Công suất phòng (M1).</summary>
    Occupancy = 0,

    /// <summary>F-15-02 ADR (M3).</summary>
    Adr = 1,

    /// <summary>F-15-03 RevPAR (M4).</summary>
    Revpar = 2,

    /// <summary>F-15-04 Doanh thu theo nhóm dịch vụ (M5).</summary>
    ServiceRevenue = 3,

    /// <summary>F-15-08 Báo cáo Night Audit (M7).</summary>
    NightAudit = 4,

    /// <summary>F-15-13 Doanh thu và số đêm theo nhóm nguồn khách / đối tác (M9).</summary>
    RevenueBySource = 5,
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả F-15-14 (M1): bảng + khối tổng hợp.</summary>
public class GuestReportGuestPageDTO : GuestReportPageDTO<GuestReportGuestRowDTO>
{
    /// <summary>Khối tổng hợp.</summary>
    public GuestReportGuestSummaryDTO Summary { get; set; } = new();
}

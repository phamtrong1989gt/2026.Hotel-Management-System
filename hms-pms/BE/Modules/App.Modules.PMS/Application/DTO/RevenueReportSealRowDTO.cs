namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng khối (h) Niêm phong của M7 (R-15-08-20, 21): số niêm phong giữ dấu lưu vs số trên báo cáo.</summary>
public class RevenueReportSealRowDTO
{
    /// <summary>Số giao dịch / Tổng doanh thu / Tổng thanh toán / Tổng tiền mặt.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Số niêm phong (null ⇒ «-»: dòng Close cũ).</summary>
    public decimal? Sealed { get; set; }

    /// <summary>Số trên báo cáo (đổi về dấu lưu).</summary>
    public decimal Reported { get; set; }

    /// <summary>Khớp / Lệch; null ⇒ «-» (ngày đã mở lại hoặc chưa niêm phong).</summary>
    public bool? Matched { get; set; }

    /// <summary>Hiệu = số trên báo cáo − số niêm phong.</summary>
    public decimal? Difference { get; set; }
}

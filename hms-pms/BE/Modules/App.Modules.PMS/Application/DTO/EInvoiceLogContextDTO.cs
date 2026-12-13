using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh màn tra cứu hoá đơn (F-09-06 R-09-06-9, 10, 41): ngày hệ thống D, thời hạn lưu, số hoá đơn quá hạn lưu, giá trị mặc định của hộp «Hoá đơn cần xem lại» (M7).</summary>
public class EInvoiceLogContextDTO
{
    /// <summary>Ngày hệ thống D (VW-01; trống khi khách sạn chưa có ngày hệ thống).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Thời hạn lưu (năm) của <c>EInvoiceSetting</c> (chưa có dòng = 10).</summary>
    public int RetentionYears { get; set; }

    /// <summary>Số hoá đơn đã quá thời hạn lưu (thẻ đếm hiện khi &gt; 0).</summary>
    public int RetentionExpiredCount { get; set; }

    /// <summary>Mặc định của hộp M7: Không lọc.</summary>
    public EInvoiceNightCheckFilter NightCheckFilter { get; set; }

    /// <summary>Mặc định của hộp M7: ngày D.</summary>
    public DateTime? NightCheckDate { get; set; }

    /// <summary>Mặc định của hộp M7: 00:00 của D (mốc đầu, không tính) [AI-PROPOSED].</summary>
    public DateTime? SignedFrom { get; set; }

    /// <summary>Mặc định của hộp M7: 00:00 của ngày sau D (mốc cuối, tính) [AI-PROPOSED].</summary>
    public DateTime? SignedTo { get; set; }
}

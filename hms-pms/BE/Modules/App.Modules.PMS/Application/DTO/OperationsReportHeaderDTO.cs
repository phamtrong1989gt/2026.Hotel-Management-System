using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Đầu báo cáo (R-15-05-40, 45): tiêu đề khách sạn (VW-07), tên báo cáo, bộ lọc, «Số liệu lúc», D, người thực hiện.</summary>
public class OperationsReportHeaderDTO
{
    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Tiêu đề báo cáo 1.</summary>
    public string? CompanyReportTitle1 { get; set; }

    /// <summary>Tiêu đề báo cáo 2.</summary>
    public string? CompanyReportTitle2 { get; set; }

    /// <summary>Logo.</summary>
    public string? Logo { get; set; }

    /// <summary>Tên báo cáo (kèm thẻ).</summary>
    public string ReportName { get; set; } = string.Empty;

    /// <summary>Bộ lọc (chuỗi; ô Tìm kiếm chỉ ghi «Tìm kiếm: có nhập»).</summary>
    public string FilterText { get; set; } = string.Empty;

    /// <summary>Bộ lọc dạng MÃ để ghi nhật ký thao tác (đặc tả: nhật ký chỉ ghi ngày, mã, cờ); không trả về giao diện.</summary>
    [Newtonsoft.Json.JsonIgnore]
    public string FilterCodes { get; set; } = string.Empty;

    /// <summary>«Số liệu lúc» (UTC+7).</summary>
    public DateTime DataAt { get; set; }

    /// <summary>Ngày hệ thống D lúc đọc.</summary>
    public DateTime SystemDate { get; set; }

    /// <summary>Người thực hiện.</summary>
    public int UserId { get; set; }

    /// <summary>Tên người thực hiện (lõi).</summary>
    public MinApplicationUserDTO? UserObject { get; set; }
}

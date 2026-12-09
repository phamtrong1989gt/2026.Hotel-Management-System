namespace App.Modules.PMS.Application.DTO;

/// <summary>Giá trị mặc định của bộ lọc và tham số hiển thị (R-07-01-39, R-07-02-29, R-07-07-10, 28).</summary>
public class DeclarationFilterDefaultsDTO
{
    /// <summary>Ngày hệ thống (VW-01); trống khi khách sạn chưa có.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Ngưỡng tuổi miễn số giấy tờ.</summary>
    public int NoIdAgeThreshold { get; set; }

    /// <summary>Số giờ giữ file xuất.</summary>
    public int ExportFileRetentionHours { get; set; }

    /// <summary>Tên khách sạn.</summary>
    public string? HotelName { get; set; }

    /// <summary>Địa chỉ khách sạn.</summary>
    public string? HotelAddress { get; set; }

    /// <summary>Mã số thuế khách sạn.</summary>
    public string? HotelTaxCode { get; set; }
}

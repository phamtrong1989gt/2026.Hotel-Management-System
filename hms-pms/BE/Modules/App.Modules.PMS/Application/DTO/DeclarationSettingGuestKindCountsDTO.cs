namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Ba số «khách theo loại» của khách sạn đang mở (R-07-05-16) và quốc tịch được coi là khách trong nước (quốc tịch nội tệ — R-07-05-12 / 17). Tính khi mở màn, không lưu.
/// </summary>
public class DeclarationSettingGuestKindCountsDTO
{
    /// <summary>Số khách Việt Nam (quốc tịch nội tệ).</summary>
    public int VietnamCount { get; set; }

    /// <summary>Số khách nước ngoài.</summary>
    public int ForeignCount { get; set; }

    /// <summary>Số khách chưa xác định loại (không tra được quốc tịch).</summary>
    public int UnknownCount { get; set; }

    /// <summary>Mã quốc tịch nội tệ; trống khi hệ thống chưa có.</summary>
    public string? DomesticNationalityCode { get; set; }

    /// <summary>Tên quốc tịch nội tệ; trống khi hệ thống chưa có.</summary>
    public string? DomesticNationalityName { get; set; }
}

using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tham số giá giờ của khách sạn đang mở (R-04-02-30).</summary>
public class TicketPriceHourSettingDTO
{
    /// <summary>Cách chọn mốc.</summary>
    public EHourTierMode HourTierMode { get; set; }

    /// <summary>Số giờ chuyển giá ngày; trống = không chuyển.</summary>
    public int? HourToDayAfterHours { get; set; }

    /// <summary>Khách sạn chưa có dòng tham số: giá trị đang trả là mặc định.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Cảnh báo mềm sau khi lưu (R-04-02-33); chỉ có ở phản hồi của lệnh lưu.</summary>
    public TicketPriceHourSettingWarningsDTO? Warnings { get; set; }
}

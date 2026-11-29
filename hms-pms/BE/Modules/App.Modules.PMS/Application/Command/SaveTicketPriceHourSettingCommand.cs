using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh lưu tham số giá giờ của khách sạn (R-04-02-30/31). Bên gọi LUÔN gửi đủ hai trường: <c>HourToDayAfterHours</c> trống nghĩa là KHÔNG chuyển giá ngày.</summary>
public class SaveTicketPriceHourSettingCommand
{
    /// <summary>Cách chọn mốc — bắt buộc.</summary>
    [Required(ErrorMessage = "Cách chọn mốc không hợp lệ")]
    [EnumDataType(typeof(EHourTierMode), ErrorMessage = "Cách chọn mốc không hợp lệ")]
    public EHourTierMode? HourTierMode { get; set; }

    /// <summary>Số giờ vượt mốc cao nhất thì chuyển sang giá ngày, 1..24; trống = không chuyển.</summary>
    [Range(1, 24, ErrorMessage = "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24")]
    public int? HourToDayAfterHours { get; set; }
}

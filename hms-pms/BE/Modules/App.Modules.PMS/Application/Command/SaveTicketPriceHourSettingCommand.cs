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

    /// <summary>Khách sạn của hộp LÚC MỞ (<c>HotelId</c> của GetSetting) — BẮT BUỘC, chỉ để ĐỐI CHIẾU, không chọn phạm vi ghi (phạm vi vẫn là khách sạn đang làm việc — A-83): trống hoặc khác khách sạn đang làm việc ⇒ từ chối, không ghi (A-142(4) — Dev chốt; bắt buộc: Dev chốt theo đề xuất reviewer 2026-12-03, A-143).</summary>
    [Required(ErrorMessage = TicketPriceForHourRules.MsgSettingHotelMissing)]
    public int? HotelId { get; set; }

    /// <summary>Mốc của dòng tham số lúc mở hộp (<c>UpdatedDate ?? CreatedDate</c>; trống khi khách sạn CHƯA có dòng): đã có dòng mà mốc trống / lệch ⇒ ERR-STATE (<c>Field = ExpectedUpdatedDate</c>), không ghi đè (A-142).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }
}

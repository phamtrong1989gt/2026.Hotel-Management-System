namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu hộp «Ngày hệ thống» (F-11-01 M1; GET <c>CurrentDate</c>). Chưa có dòng <c>TimeSystem</c> ⇒ <see cref="HasBusinessDate"/> = false, <see cref="BusinessDate"/> và <see cref="LagDays"/> trống (R-11-01-17).</summary>
public class NightAuditCurrentDateDTO
{
    /// <summary>Khách sạn của vai trò đang dùng.</summary>
    public int HotelId { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string HotelCode { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Khách sạn đã có ngày hệ thống hay chưa.</summary>
    public bool HasBusinessDate { get; set; }

    /// <summary>Ngày hệ thống (VW-01); trống khi chưa có dòng.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Ngày đồng hồ theo UTC+7 — tính ra khi đọc, không lưu (R-11-01-14).</summary>
    public DateTime ClockDate { get; set; }

    /// <summary><see cref="ClockDate"/> trừ <see cref="BusinessDate"/> (ngày): dương = trễ, âm = vượt ngày đồng hồ; trống khi chưa có dòng (R-11-01-15).</summary>
    public int? LagDays { get; set; }
}

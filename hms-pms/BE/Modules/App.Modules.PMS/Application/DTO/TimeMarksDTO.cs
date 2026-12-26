namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// MỐC GIỜ do MÁY CHỦ tính (A-233; R-06-05-19, R-06-07-7, R-06-09-18, R-06-01-10) — dựng bằng <see cref="ReservationActualTimeRules.Marks"/>, giao diện KHÔNG đọc đồng hồ máy trạm.
/// Mọi mốc đến PHÚT, Kind không xác định (giờ khách sạn). Giao diện cộng thêm thời gian đã trôi từ lúc nhận, không vượt <see cref="Limit"/>.
/// </summary>
public class TimeMarksDTO
{
    /// <summary>Ngày hệ thống (00:00).</summary>
    public DateTime SystemDate { get; set; }

    /// <summary>Giờ máy chủ lúc trả.</summary>
    public DateTime ServerNow { get; set; }

    /// <summary>Mốc mặc định của giờ trả / vào / rời THỰC TẾ (và của giờ nhận thuê giờ).</summary>
    public DateTime ActualDefault { get; set; }

    /// <summary>Mốc mặc định của giờ NHẬN thực tế: thuê ngày khi <see cref="ClockPast"/> ⇒ 23:59 ngày hệ thống; còn lại = <see cref="ActualDefault"/>. Lệnh không biết loại thuê (ngữ cảnh form) trả bản thuê ngày.</summary>
    public DateTime CheckInDefault { get; set; }

    /// <summary>Chặn dưới của giờ thực tế (00:00 ngày hệ thống; đồng hồ chưa tới ngày hệ thống ⇒ 00:00 ngày đồng hồ).</summary>
    public DateTime ActualMin { get; set; }

    /// <summary>Chặn trên của giờ thực tế lúc trả.</summary>
    public DateTime ActualMax { get; set; }

    /// <summary>Giờ nghiệp vụ lúc trả (hạn tạm giữ so với mốc này).</summary>
    public DateTime BusinessNow { get; set; }

    /// <summary>Cận cuối: 23:59 của ngày hệ thống.</summary>
    public DateTime Limit { get; set; }

    /// <summary>Đồng hồ CHƯA tới ngày hệ thống.</summary>
    public bool ClockBehind { get; set; }

    /// <summary>Đồng hồ đã QUA ngày hệ thống (chưa Đóng ngày, đã qua nửa đêm) — hộp Check-in thuê ngày hiện câu nhắc.</summary>
    public bool ClockPast { get; set; }
}

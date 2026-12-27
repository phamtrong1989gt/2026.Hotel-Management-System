namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngày hệ thống của khách sạn đang làm việc (GET GetSystemDate) — cho ô «Ngày bắt đầu» mặc định và chặn chọn ngày trước đó (R-02-06-4).</summary>
public class RoomBlockSystemDateDTO
{
    /// <summary>Ngày hệ thống (00:00).</summary>
    public DateTime Date { get; set; }

    /// <summary>Ngày đồng hồ trừ ngày hệ thống (dương = ngày hệ thống trễ, âm = vượt đồng hồ) — thanh trên tô màu theo số này (A-237).</summary>
    public int? LagDays { get; set; }
}

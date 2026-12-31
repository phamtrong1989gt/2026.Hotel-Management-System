namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng đang giữ chỗ. <see cref="Status"/> theo trạng thái phòng-đơn của PMS (1 Booked, 3 In-house), 99 = khoá phòng.</summary>
public class ChannelSyncHoldDTO
{
    public int Id { get; set; }

    /// <summary>Trống = chưa xếp phòng.</summary>
    public string Room { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khách (chỉ khi có quyền xem đặt phòng) hoặc lý do khoá.</summary>
    public string? Guest { get; set; }

    public DateTime From { get; set; }

    public DateTime? To { get; set; }

    public int Status { get; set; }

    /// <summary>Đơn từ kênh chưa vào đặt phòng (đếm chung với Booked).</summary>
    public bool ChannelOrder { get; set; }
}

namespace App.Modules.PMS.Application.Command;

/// <summary>Khoảng đang xem của lịch kênh (R-16-05-1).</summary>
public class ChannelSyncRangeCommand
{
    /// <summary>Trống = ngày hệ thống.</summary>
    public DateTime? From { get; set; }

    /// <summary>Số ngày 1…31; trống = 31.</summary>
    public int? Days { get; set; }

    /// <summary>Trống = mọi loại phòng đã ghép.</summary>
    public List<int>? RoomTypeIds { get; set; }
}

using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncBoardDTO
{
    /// <summary>Trống = dùng được; <c>OFF</c> đang tắt Hotel Link; <c>NO_MAP</c> chưa ghép loại phòng; <c>NO_SYSTEM_DATE</c> chưa có ngày hệ thống.</summary>
    public string? NotReady { get; set; }

    public EChannelMode Mode { get; set; }

    public DateTime SystemDate { get; set; }

    public DateTime From { get; set; }

    public DateTime To { get; set; }

    /// <summary>Đêm cuối được đẩy theo «Số ngày đẩy trước»; ô sau ngày này khoá.</summary>
    public DateTime PushUntil { get; set; }

    public List<ChannelSyncRoomDTO> Rooms { get; set; } = [];

    /// <summary>Tên loại phòng đang bán mà chưa ghép.</summary>
    public List<string> Unmapped { get; set; } = [];

    public ChannelSyncStatusDTO Status { get; set; } = new();
}

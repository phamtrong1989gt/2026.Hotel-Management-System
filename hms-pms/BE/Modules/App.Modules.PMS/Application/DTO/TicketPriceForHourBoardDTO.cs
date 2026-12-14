using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu đủ để vẽ màn «Giá theo giờ» của một nhóm đối tác trong khách sạn đang mở.</summary>
public class TicketPriceForHourBoardDTO
{
    /// <summary>Nhóm đang trả dữ liệu; trống khi khách sạn chưa có nhóm đối tác.</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Nhóm đối tác để chọn (đang Sử dụng, và nhóm đã ngừng còn bảng giá).</summary>
    public List<TicketPriceForHourGroupDTO> PartnerGroups { get; set; } = [];

    /// <summary>Loại phòng của khách sạn (đang Sử dụng, và loại đã ngừng còn bảng giá của nhóm này).</summary>
    public List<TicketPriceForHourRoomDTO> RoomTypes { get; set; } = [];

    /// <summary>Mọi bảng giá của nhóm này kèm mốc.</summary>
    public List<TicketPriceForHourTableDTO> Tables { get; set; } = [];

    /// <summary>Cách chọn mốc của khách sạn (chưa có tham số ⇒ mặc định — R-04-02-30).</summary>
    public EHourTierMode HourTierMode { get; set; }

    /// <summary>Số giờ vượt mốc cuối thì chuyển giá ngày; trống = không chuyển.</summary>
    public int? HourToDayAfterHours { get; set; }

    /// <summary>Phút ân hạn của khách sạn (trừ trước khi làm tròn lên giờ) — chỉ để diễn giải.</summary>
    public int GraceMinutes { get; set; }
}

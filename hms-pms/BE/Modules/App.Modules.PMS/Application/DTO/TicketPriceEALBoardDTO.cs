using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu đủ để vẽ màn «Phụ phí đến sớm và về muộn» của một nhóm đối tác trong khách sạn đang mở (R-04-03-25).</summary>
public class TicketPriceEALBoardDTO
{
    /// <summary>Nhóm đang trả dữ liệu; trống khi khách sạn chưa có nhóm đối tác.</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Nhóm đối tác để chọn (đang Sử dụng, và nhóm đã ngừng còn bảng phụ phí).</summary>
    public List<TicketPriceEALGroupDTO> PartnerGroups { get; set; } = [];

    /// <summary>Loại phòng của khách sạn (đang Sử dụng, và loại đã ngừng còn bảng của nhóm này).</summary>
    public List<TicketPriceEALRoomDTO> RoomTypes { get; set; } = [];

    /// <summary>Mọi bảng phụ phí của nhóm này kèm mốc.</summary>
    public List<TicketPriceEALTableDTO> Tables { get; set; } = [];

    /// <summary>Cách chọn mốc của khách sạn (chưa có tham số ⇒ mặc định — R-04-03-32).</summary>
    public EHourTierMode HourTierMode { get; set; }

    /// <summary>Phút ân hạn của khách sạn — chỉ để diễn giải.</summary>
    public int GraceMinutes { get; set; }

    /// <summary>Giờ chuẩn nhận phòng <c>HH:mm</c> — mốc «đến sớm» tính ngược từ giờ này.</summary>
    public string CheckInTime { get; set; } = string.Empty;

    /// <summary>Giờ chuẩn trả phòng <c>HH:mm</c> — mốc «về muộn» tính từ giờ này.</summary>
    public string CheckOutTime { get; set; } = string.Empty;
}

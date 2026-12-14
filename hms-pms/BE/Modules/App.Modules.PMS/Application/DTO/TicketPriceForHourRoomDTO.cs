namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại phòng ở cột trái của màn «Giá theo giờ».</summary>
public class TicketPriceForHourRoomDTO
{
    /// <summary>Id loại phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang Sử dụng (loại đã ngừng chỉ xuất hiện khi còn bảng giá của nhóm đang xem).</summary>
    public bool Status { get; set; }
}

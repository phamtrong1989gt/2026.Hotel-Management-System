namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô chọn / ô lọc loại phòng.</summary>
public class TicketPriceForHourRoomTypeOptionDTO
{
    /// <summary>Id loại phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiện trong ô chọn.</summary>
    public string DisplayName { get; set; } = string.Empty;
}

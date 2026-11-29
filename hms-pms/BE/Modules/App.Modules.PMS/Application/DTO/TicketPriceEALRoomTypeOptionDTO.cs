namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô chọn / ô lọc «Loại phòng» trong module phụ phí (chỉ khách sạn đang mở — R-04-03-2).</summary>
public class TicketPriceEALRoomTypeOptionDTO
{
    /// <summary>Id loại phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiện trong ô chọn («Mã - Tên»).</summary>
    public string DisplayName { get; set; } = string.Empty;
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu các ô chọn của màn Giá theo ngày và hộp Sao chép giá.</summary>
public class DayPriceOptionsDTO
{
    /// <summary>Loại phòng đang Sử dụng, sắp theo Thứ tự rồi Mã.</summary>
    public List<DayPriceRoomTypeOptionDTO> RoomTypes { get; set; } = [];

    /// <summary>Nhóm nguồn khách đang Sử dụng, sắp theo Tên.</summary>
    public List<DayPriceGroupOptionDTO> PartnerGroups { get; set; } = [];
}

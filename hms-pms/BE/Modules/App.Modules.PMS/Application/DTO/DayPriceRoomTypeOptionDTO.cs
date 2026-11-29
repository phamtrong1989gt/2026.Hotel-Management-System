namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại phòng đang Sử dụng cho ô chọn của màn Giá theo ngày (R-04-01-3).</summary>
public class DayPriceRoomTypeOptionDTO
{
    /// <summary>Id loại phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string Name { get; set; } = string.Empty;
}

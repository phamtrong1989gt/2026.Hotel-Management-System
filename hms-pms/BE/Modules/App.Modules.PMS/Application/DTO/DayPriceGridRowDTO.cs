namespace App.Modules.PMS.Application.DTO;

/// <summary>Một hàng của lưới giá = một loại phòng đang Sử dụng đã chọn.</summary>
public class DayPriceGridRowDTO
{
    /// <summary>Id loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Giá theo đúng thứ tự <see cref="DayPriceGridDTO.Dates"/>; <c>null</c> = chưa có bản ghi (khác giá 0 — R-04-01-9/16).</summary>
    public List<decimal?> Prices { get; set; } = [];
}

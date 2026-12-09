namespace App.Modules.PMS.Application.DTO;

/// <summary>Một tầng của bộ lọc Tầng (GET GetContext) — thuộc khu vực loại Hotel, sắp Floor.Order (R-05-01-21).</summary>
public class RoomPlanFloorOptionDTO
{
    /// <summary>Id tầng.</summary>
    public int Id { get; set; }

    /// <summary>Khu vực chứa tầng.</summary>
    public int ZoneId { get; set; }

    /// <summary>Tên tầng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Thứ tự tầng.</summary>
    public int Order { get; set; }
}

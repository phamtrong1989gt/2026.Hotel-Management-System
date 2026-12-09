namespace App.Modules.PMS.Application.DTO;

/// <summary>Một màu của bảng màu ColorVisitors (R-05-04-18).</summary>
public class RoomPlanColorDTO
{
    /// <summary>Mã #RRGGBB.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên màu.</summary>
    public string Name { get; set; } = string.Empty;
}

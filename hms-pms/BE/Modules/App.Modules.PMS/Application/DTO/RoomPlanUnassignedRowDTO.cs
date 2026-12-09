namespace App.Modules.PMS.Application.DTO;

/// <summary>Một hàng (loại phòng) của khối Chưa gán phòng (R-05-01-21).</summary>
public class RoomPlanUnassignedRowDTO
{
    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Mã loại.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mỗi ngày của khoảng xem một ô.</summary>
    public List<RoomPlanUnassignedCellDTO> Cells { get; set; } = [];
}

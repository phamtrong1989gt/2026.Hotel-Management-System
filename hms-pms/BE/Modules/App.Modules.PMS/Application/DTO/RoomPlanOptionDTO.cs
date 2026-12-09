namespace App.Modules.PMS.Application.DTO;

/// <summary>Một lựa chọn của bộ lọc Sơ đồ phòng (loại phòng / khu vực — GET GetContext).</summary>
public class RoomPlanOptionDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sức chứa chuẩn (chỉ loại phòng; Adults mặc định — R-05-04-16).</summary>
    public int GuestNumber { get; set; }
}

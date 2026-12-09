namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm khu ▸ tầng của Sơ đồ phòng kèm số phòng thuộc tập hiển thị sau bộ lọc (R-05-01-21, 38; R-05-02-14).</summary>
public class RoomPlanGroupDTO
{
    /// <summary>Khu vực.</summary>
    public int ZoneId { get; set; }

    /// <summary>Mã khu vực.</summary>
    public string ZoneCode { get; set; } = string.Empty;

    /// <summary>Tên khu vực.</summary>
    public string ZoneName { get; set; } = string.Empty;

    /// <summary>Tầng.</summary>
    public int FloorId { get; set; }

    /// <summary>Tên tầng.</summary>
    public string FloorName { get; set; } = string.Empty;

    /// <summary>Thứ tự tầng.</summary>
    public int FloorOrder { get; set; }

    /// <summary>Số phòng của nhóm sau lọc loại / khu / tầng.</summary>
    public int RoomCount { get; set; }

    /// <summary>Số phòng khớp Mã đặt phòng (chỉ khi lọc Mã đặt phòng — R-05-02-29).</summary>
    public int? BookingMatchCount { get; set; }
}

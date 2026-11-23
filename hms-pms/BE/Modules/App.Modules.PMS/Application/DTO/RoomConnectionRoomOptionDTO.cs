namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng của ô chọn «Thêm phòng thông nhau» (F-02-07 M6; <c>DisplayName</c> = «Mã - Tầng - Loại phòng»).</summary>
public class RoomConnectionRoomOptionDTO
{
    /// <summary>Id phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên tầng.</summary>
    public string FloorName { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Chữ hiển thị.</summary>
    public string DisplayName { get; set; } = string.Empty;
}

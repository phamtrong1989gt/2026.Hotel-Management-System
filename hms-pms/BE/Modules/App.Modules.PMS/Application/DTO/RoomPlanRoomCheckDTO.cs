namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả kiểm một phòng cho hộp tạo đơn (GET CheckRooms — R-05-04-4, 7, 15).</summary>
public class RoomPlanRoomCheckDTO
{
    /// <summary>Phòng.</summary>
    public int RoomId { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Sức chứa chuẩn (Adults mặc định — R-05-04-16).</summary>
    public int GuestNumber { get; set; }

    /// <summary>Đặt được.</summary>
    public bool Bookable { get; set; }

    /// <summary>CELL_NOT_BOOKABLE · ROOM_LIMIT · ROOM_OUT_OF_SET (null khi đặt được).</summary>
    public string? ReasonCode { get; set; }

    /// <summary>Câu hiển thị.</summary>
    public string? Message { get; set; }
}

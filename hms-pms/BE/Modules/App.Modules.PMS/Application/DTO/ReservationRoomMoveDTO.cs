namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng khối «Lịch sử đổi phòng» (F-06-06 R-06-06-31): thời điểm, phòng / loại phòng cũ và mới, lý do, người đổi. Chỉ đọc.</summary>
public class ReservationRoomMoveDTO
{
    /// <summary>Id dòng <c>RoomMoveHistory</c>.</summary>
    public int Id { get; set; }

    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Phòng cũ.</summary>
    public int FromRoomId { get; set; }

    /// <summary>Mã phòng cũ.</summary>
    public string? FromRoomCode { get; set; }

    /// <summary>Tên loại phòng cũ.</summary>
    public string? FromRoomTypeName { get; set; }

    /// <summary>Phòng mới.</summary>
    public int ToRoomId { get; set; }

    /// <summary>Mã phòng mới.</summary>
    public string? ToRoomCode { get; set; }

    /// <summary>Tên loại phòng mới.</summary>
    public string? ToRoomTypeName { get; set; }

    /// <summary>Thời điểm đổi (UTC+7).</summary>
    public DateTime MovedDate { get; set; }

    /// <summary>Ngày hệ thống lúc đổi.</summary>
    public DateOnly? MovedDateSystem { get; set; }

    /// <summary>Lý do.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Người đổi.</summary>
    public int CreatedUser { get; set; }
}

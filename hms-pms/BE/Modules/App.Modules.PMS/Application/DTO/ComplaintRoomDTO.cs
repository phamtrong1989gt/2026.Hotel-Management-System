using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng-đơn của đơn (VW-03 + số phòng VW-07).</summary>
public class ComplaintRoomDTO
{
    /// <summary>Mã phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Phòng đang gán (trống = chưa xếp phòng).</summary>
    public int? RoomId { get; set; }

    /// <summary>Số phòng.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Trạng thái phòng-đơn (SM-01).</summary>
    public EReservationRoomStatus Status { get; set; }
}

using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng-đơn trong bảng Danh sách phòng (VW-03, R-06-01-14). Số đêm TÍNH RA (không cột <c>Nights</c>); <see cref="FolioBalance"/> chờ MOD-08 (null).</summary>
public class ReservationRoomDTO
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public int? RoomId { get; set; }
    public string? RoomCode { get; set; }
    public string? FloorName { get; set; }
    public EReservationRoomStatus Status { get; set; }
    public ERentalType RentalType { get; set; }
    public DateTime CheckInTime { get; set; }
    public DateTime CheckOutTime { get; set; }
    public int Nights { get; set; }
    public int Adults { get; set; }
    public int Childrens { get; set; }
    public int Babies { get; set; }
    public bool IsBreakfast { get; set; }
    public string? Note { get; set; }
    public bool IsDefaultPrice { get; set; }
    public decimal Price { get; set; }
    public DateTime? ActualCheckInTime { get; set; }
    public DateOnly? StatusDateSystem { get; set; }
    public int GuestCount { get; set; }
    public string? RepresentativeGuestName { get; set; }
    public bool NeedsReassign { get; set; }
    public decimal? FolioBalance { get; set; }
}

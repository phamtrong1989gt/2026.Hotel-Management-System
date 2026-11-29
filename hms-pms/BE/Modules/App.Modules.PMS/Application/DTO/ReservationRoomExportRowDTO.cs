namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng file xuất danh sách phòng-đơn (R-06-01-19): KHÔNG có số giấy tờ, điện thoại, email, địa chỉ của khách; chỉ họ tên khách đại diện.</summary>
public class ReservationRoomExportRowDTO
{
    public int Id { get; set; }
    public string? RoomTypeName { get; set; }
    public string? RoomCode { get; set; }
    public string RentalType { get; set; } = string.Empty;
    public DateTime CheckInTime { get; set; }
    public DateTime CheckOutTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public int GuestCount { get; set; }
    public string? RepresentativeGuestName { get; set; }
    public decimal? FolioBalance { get; set; }
}

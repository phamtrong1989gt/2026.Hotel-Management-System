using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng khách trong phòng (R-06-01-16, R-06-09-20): hồ sơ đọc qua VW-09 + giờ vào / rời riêng. <see cref="DocumentState"/> tính ra mỗi lần đọc (Enough / NoDocument / Missing); số giấy tờ ĐẦY ĐỦ như MOD-03 lưu (D90).</summary>
public class ReservationGuestDTO
{
    public int Id { get; set; }
    public int ReservationRoomId { get; set; }
    public int CustomerId { get; set; }
    public string? FullName { get; set; }
    public string? IdentificationCard { get; set; }
    public EIdentificationType? IdentificationType { get; set; }
    public string DocumentState { get; set; } = string.Empty;
    public string? DocumentReason { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public DateTime? Birthday { get; set; }
    public ESex? Sex { get; set; }
    public int? NationalityId { get; set; }
    public int? GuestClassId { get; set; }
    public string? GuestClassName { get; set; }
    public bool ConsentEmail { get; set; }
    public bool ConsentSms { get; set; }
    public DateTime CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public bool NoIdDocument { get; set; }
    public bool IsAnonymized { get; set; }
}

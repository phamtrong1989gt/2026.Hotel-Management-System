using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng danh sách đơn (F-06-01 R-06-01-9): mã đặt phòng, đối tác, người đặt, trạng thái, người tạo / sửa. <c>Id</c> là mã kỹ thuật (giao diện KHÔNG hiện cho người dùng).</summary>
public class ReservationDTO
{
    public int Id { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public EReservationRoomStatus Status { get; set; }
    public int PartnerId { get; set; }
    public string? PartnerName { get; set; }
    public string? PartnerGroupName { get; set; }
    public string OrdererFullName { get; set; } = string.Empty;
    public string? OrdererPhone { get; set; }
    public string? OrdererEmail { get; set; }
    public string? BookingName { get; set; }
    public string? OnlineCode { get; set; }
    public ERentalType RentalType { get; set; }
    public bool IsVisitors { get; set; }
    public bool IsHold { get; set; }
    public DateTime? HoldUntil { get; set; }
    public bool IsHoldOverdue { get; set; }
    public DateTime? Arrival { get; set; }
    public DateTime? Departure { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedDate { get; set; }
    public int CreatedUser { get; set; }
    public MinApplicationUserDTO? CreatedUserObject { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public int? UpdatedUser { get; set; }
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}

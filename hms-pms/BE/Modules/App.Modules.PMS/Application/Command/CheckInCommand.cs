using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Check-in một phòng-đơn (POST CheckIn; K05, F-06-05 R-06-05-17/24/26). <see cref="ExpectedDate"/> dạng <c>yyyy-MM-dd</c> (lệch ⇒ <c>ERR-DAY</c>).</summary>
public class CheckInCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Trạng thái giao diện đã đọc (Booked = 1).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Phòng giao diện đã đọc.</summary>
    public int? ExpectedRoomId { get; set; }

    /// <summary>Ngày hệ thống giao diện đã đọc (<c>yyyy-MM-dd</c>).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Người dùng đã xác nhận các cảnh báo mềm («Vẫn Check-in?»).</summary>
    public bool AcknowledgedWarnings { get; set; }

    /// <summary>Khách được tick «đồng ý nhận thông báo» (R-06-05-24): sau commit gọi CMD-09 Email rồi SMS.</summary>
    public List<int>? ConsentCustomerIds { get; set; }

    /// <summary>Mã ý định thao tác (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

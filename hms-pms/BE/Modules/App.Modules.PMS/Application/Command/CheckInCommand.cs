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

    /// <summary>Giờ nhận THỰC TẾ người dùng đã xác nhận (dev chốt 2026-12-04, decisions #101): mặc định NGÀY HỆ THỐNG + giờ hiện tại lúc mở hộp, sửa được giờ; trống ⇒ NGÀY HỆ THỐNG + giờ hiện tại lúc ghi (lô / client cũ) — ĐỔI 2026-12-04 theo dev (decisions #102 mục 4).
    /// Giới hạn: không sau giờ nghiệp vụ hiện tại (<see cref="ReservationActualTimeRules.BusinessNow"/>), không trước ngày hệ thống (<see cref="ReservationActualTimeRules"/>) — sai ⇒ lỗi ô <c>ActualCheckInTime</c>.</summary>
    public DateTime? ActualCheckInTime { get; set; }

    /// <summary>Mã ý định thao tác (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

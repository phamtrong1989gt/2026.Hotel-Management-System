using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Huỷ (POST Cancel; K08) hoặc NoShow (POST NoShow; K09) MỘT phòng-đơn Booked (F-06-08 R-06-08-3…22).</summary>
public class CancelReservationRoomCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Lý do (bắt buộc khi phòng-đơn đã từng hoàn tác Check-in hoặc huỷ đơn tạm giữ của người khác; ≤ 500).</summary>
    public string? Reason { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

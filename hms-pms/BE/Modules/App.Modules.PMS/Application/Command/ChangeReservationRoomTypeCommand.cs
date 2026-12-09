using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đổi loại phòng của phòng-đơn Booked (POST ChangeRoomType; M06-F04-CHANGE_ROOM_TYPE, F-06-04 R-06-04-20; nhạy cảm, lý do bắt buộc).</summary>
public class ChangeReservationRoomTypeCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Loại phòng mới (đang Sử dụng, cùng khách sạn).</summary>
    [Required(ErrorMessage = "Loại phòng không được để trống")]
    public int? RoomTypeId { get; set; }

    /// <summary>0 = giữ giá đã bán · 1 = tính lại theo loại mới từ ngày hệ thống.</summary>
    [Required(ErrorMessage = "Chọn cách tính giá")]
    [Range(0, 1, ErrorMessage = "Cách tính giá chỉ nhận 0 hoặc 1")]
    public int? PriceMode { get; set; }

    /// <summary>Lý do (bắt buộc, ≤ 500).</summary>
    public string? Reason { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Dấu phiên bản: <c>UpdatedDate</c> của phòng-đơn lúc mở hộp (trống nếu chưa sửa lần nào).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

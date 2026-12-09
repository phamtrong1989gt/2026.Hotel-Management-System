using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh cập nhật phòng-đơn (POST EditRoom; M06-F04-EDIT_ROOM + SHORTEN_STAY, F-06-04 R-06-04-3, -11…14, -23, -26): ngày nhận / trả, số khách, bữa sáng, ghi chú; Booked đổi ngày có phòng ⇒ <see cref="RoomId"/> (giữ phòng cũ hoặc xếp lại). Gửi ĐỦ mọi trường (lessons #13).</summary>
public class EditReservationRoomCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Dấu phiên bản: <c>UpdatedDate</c> của phòng-đơn lúc mở hộp (trống nếu chưa sửa lần nào).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Ngày giờ nhận (Checkin: phải giữ nguyên).</summary>
    [Required(ErrorMessage = "Ngày nhận không được để trống")]
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày giờ trả.</summary>
    [Required(ErrorMessage = "Ngày trả không được để trống")]
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Phòng sau khi đổi ngày (phòng-đơn Booked đã có phòng; trống = giữ phòng hiện tại).</summary>
    public int? RoomId { get; set; }

    /// <summary>Người lớn 0…100.</summary>
    [Required(ErrorMessage = "Số khách từ 0 đến 100")]
    public int? Adults { get; set; }

    /// <summary>Trẻ em 0…100.</summary>
    [Required(ErrorMessage = "Số khách từ 0 đến 100")]
    public int? Childrens { get; set; }

    /// <summary>Em bé 0…100.</summary>
    [Required(ErrorMessage = "Số khách từ 0 đến 100")]
    public int? Babies { get; set; }

    /// <summary>Bữa sáng.</summary>
    [Required(ErrorMessage = "Thiếu ô Bữa sáng")]
    public bool? IsBreakfast { get; set; }

    /// <summary>Ghi chú phòng-đơn (≤ 1000, OQ-M06-018).</summary>
    [MaxLength(1000, ErrorMessage = "Ghi chú tối đa 1000 ký tự")]
    public string? Note { get; set; }

    /// <summary>Lý do rút ngày trả (bắt buộc khi rút ngắn phòng-đơn Checkin; cần quyền ShortenStay).</summary>
    public string? ShortenStayReason { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

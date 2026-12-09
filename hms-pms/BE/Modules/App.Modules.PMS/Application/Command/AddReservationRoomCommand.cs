using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh thêm MỘT phòng-đơn vào đơn (POST AddRoom; K03, F-06-04 R-06-04-15).</summary>
public class AddReservationRoomCommand
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Trạng thái đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Dấu phiên bản: <c>UpdatedDate</c> của đơn lúc mở hộp (trống nếu chưa sửa lần nào).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Loại phòng (đang Sử dụng, cùng khách sạn).</summary>
    [Required(ErrorMessage = "Loại phòng không được để trống")]
    public int? RoomTypeId { get; set; }

    /// <summary>Phòng (tuỳ chọn; trống, đúng loại, không khoá — F-06-03).</summary>
    public int? RoomId { get; set; }

    /// <summary>Ngày giờ nhận.</summary>
    [Required(ErrorMessage = "Ngày nhận không được để trống")]
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày giờ trả.</summary>
    [Required(ErrorMessage = "Ngày trả không được để trống")]
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Người lớn 0…100 (trống = sức chứa của loại phòng).</summary>
    public int? Adults { get; set; }

    /// <summary>Trẻ em 0…100.</summary>
    public int? Childrens { get; set; }

    /// <summary>Em bé 0…100.</summary>
    public int? Babies { get; set; }

    /// <summary>Bữa sáng.</summary>
    [Required(ErrorMessage = "Thiếu ô Bữa sáng")]
    public bool? IsBreakfast { get; set; }

    /// <summary>Ghi chú phòng-đơn (≤ 1000, OQ-M06-018).</summary>
    [MaxLength(1000, ErrorMessage = "Ghi chú tối đa 1000 ký tự")]
    public string? Note { get; set; }

    /// <summary>Dùng giá nhập tay (thuê ngày; đã gồm thuế phí) thay giá VW-08.</summary>
    public bool UseManualPrice { get; set; }

    /// <summary>Giá nhập tay cho mọi đêm (0…9.999.999.999.999).</summary>
    public decimal? ManualPrice { get; set; }

    /// <summary>Lý do giá nhập tay (bắt buộc khi dùng, ≤ 500).</summary>
    public string? ManualPriceReason { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

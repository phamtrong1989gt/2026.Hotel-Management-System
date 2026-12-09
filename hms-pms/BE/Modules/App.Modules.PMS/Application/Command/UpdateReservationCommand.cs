using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh sửa thông tin đơn (POST Edit; M06-F04-EDIT, F-06-04 R-06-04-4…7, -25). Gửi ĐỦ mọi trường (lessons #13: cờ bool là kiểu nullable + [Required] — client bỏ trường thì bị từ chối, không lặng lẽ tắt cờ).</summary>
public class UpdateReservationCommand
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Trạng thái đơn giao diện đã đọc.</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Dấu phiên bản: <c>UpdatedDate</c> của đơn lúc mở hộp (trống nếu chưa sửa lần nào).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Họ tên người đặt (bắt buộc, ≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Họ tên người đặt tối đa 100 ký tự")]
    public string? OrdererFullName { get; set; }

    /// <summary>Điện thoại người đặt (≤ 20; chỉ kiểm định dạng khi ĐỔI — R-06-04-6).</summary>
    [MaxLength(20, ErrorMessage = "Điện thoại người đặt tối đa 20 ký tự")]
    public string? OrdererPhone { get; set; }

    /// <summary>Email người đặt (≤ 100; chỉ kiểm định dạng khi ĐỔI).</summary>
    [MaxLength(100, ErrorMessage = "Email người đặt tối đa 100 ký tự")]
    public string? OrdererEmail { get; set; }

    /// <summary>Khách làm người đặt (trống = bỏ liên kết; KHÔNG đổi ba cột bản chụp).</summary>
    public int? OrdererCustomerId { get; set; }

    /// <summary>Hình thức thanh toán.</summary>
    [Required(ErrorMessage = "Bạn chưa chọn hình thức thanh toán")]
    public int? PaymentId { get; set; }

    /// <summary>Nguồn đặt phòng (tuỳ chọn).</summary>
    public int? BookingStatusId { get; set; }

    /// <summary>Mã đặt phòng ngoài (≤ 100; trùng trong khách sạn ⇒ ONLINE_CODE_DUPLICATE).</summary>
    [MaxLength(100, ErrorMessage = "Mã đặt phòng trực tuyến tối đa 100 ký tự")]
    public string? OnlineCode { get; set; }

    /// <summary>Khách đoàn.</summary>
    [Required(ErrorMessage = "Thiếu ô Khách đoàn")]
    public bool? IsVisitors { get; set; }

    /// <summary>Tên đoàn (≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Tên đoàn tối đa 100 ký tự")]
    public string? BookingName { get; set; }

    /// <summary>Màu đoàn (≤ 20).</summary>
    [MaxLength(20, ErrorMessage = "Màu đoàn tối đa 20 ký tự")]
    public string? ColorVisitors { get; set; }

    /// <summary>Bữa sáng của đơn.</summary>
    [Required(ErrorMessage = "Thiếu ô Bữa sáng")]
    public bool? IsBreakfast { get; set; }

    /// <summary>Tự động chuyển qua FOLIO Main (DC-17).</summary>
    [Required(ErrorMessage = "Thiếu ô Tự động chuyển qua FOLIO Main")]
    public bool? AutoMoveToMain { get; set; }

    /// <summary>Giữ phòng đến (chỉ khi đơn đang tạm giữ; kiểm không nhỏ hơn hiện tại CHỈ khi đổi — R-06-04-5).</summary>
    public DateTime? HoldUntil { get; set; }

    /// <summary>Ghi chú đơn (≤ 2000).</summary>
    [MaxLength(2000, ErrorMessage = "Ghi chú tối đa 2000 ký tự")]
    public string? Note { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08): sinh khi mở hộp, giữ khi bấm lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

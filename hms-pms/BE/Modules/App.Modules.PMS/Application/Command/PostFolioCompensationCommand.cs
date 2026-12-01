using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Ghi đền bù thẳng ở Folio (POST PostCompensation; F-08-02 R-08-02-36…41, M8; chỉ khi CF-29 Tắt): hệ thống dùng dịch vụ gán <c>COMPENSATION</c>, <c>Quantity</c> −1, <c>Price</c> = số tiền; hành động nhạy cảm (<c>default: deny</c>).</summary>
public class PostFolioCompensationCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Phòng liên quan (BẮT BUỘC; phòng-đơn bất kỳ của đơn kể cả đã Checkout) — R-08-02-37(b).</summary>
    [Required(ErrorMessage = "Dịch vụ này bắt buộc chọn phòng")]
    public int? UseReservationRoomId { get; set; }

    /// <summary>Phòng-đơn của Folio chịu ghi; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) chịu ghi.</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Số tiền đền bù: số nguyên đồng DƯƠNG (R-08-02-36).</summary>
    [Required(ErrorMessage = "Số tiền đền bù phải lớn hơn 0")]
    public decimal? Amount { get; set; }

    /// <summary>Lý do (1..500) — lưu ở <c>Note</c> (R-08-02-39).</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-02-19).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-02-18).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

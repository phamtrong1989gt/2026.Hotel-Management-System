using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Thanh toán thay khách bỏ đi (POST PostPaymentOnBehalf; K15 điểm vào <c>M08-F03-PAY_ON_BEHALF</c>, F-08-03 R-08-03-26, 27, M11): một thanh toán THẬT (<c>PaymentKind</c> 0) vào bill còn nợ, MỘT ô lý do bắt buộc (lưu ở <c>Note</c> và nhật ký).
/// Bill phải có số dư DƯƠNG và số tiền không vượt số dư đó; khoá <c>Reservation</c> ĐỘC QUYỀN. Hành động nhạy cảm (<c>default: deny</c>). Cờ «thay khách bỏ đi» do máy chủ đặt theo điểm vào (người gọi không tự khai).
/// </summary>
public class PostFolioPaymentOnBehalfCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Id dịch vụ phương thức (Payment, <c>PaymentKind</c> 0, đang Sử dụng).</summary>
    [Required(ErrorMessage = "Vui lòng chọn phương thức")]
    public int? ServiceId { get; set; }

    /// <summary>Phòng-đơn của Folio đích; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) đích 1..CF-08.</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Số tiền: số nguyên đồng dương, không vượt số dư dương của bill (R-08-03-27).</summary>
    [Required(ErrorMessage = "Số tiền không thể bằng 0")]
    public decimal? Amount { get; set; }

    /// <summary>Mã tham chiếu 1..50 ký tự (bắt buộc theo cờ <c>RequirePaymentRef</c> của dịch vụ).</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Lý do 1..500 sau khi cắt khoảng trắng — lưu ở <c>Note</c> của giao dịch và ở nhật ký (R-08-03-26).</summary>
    [Required(ErrorMessage = "Hãy nhập lý do")]
    public string? Reason { get; set; }

    /// <summary>«Trả cho phòng» (R-08-03-41): trống = theo Folio; <c>ROOM</c> / <c>DUE_ROOMS</c> / <c>NONE</c> như <see cref="PostFolioPaymentCommand.PayFor"/>.</summary>
    [MaxLength(12)]
    public string? PayFor { get; set; }

    /// <summary>Phòng-đơn được tính khi <see cref="PayFor"/> = <c>ROOM</c>.</summary>
    public int? PayForRoomId { get; set; }

    /// <summary>Người dùng đã xác nhận cảnh báo mềm «trùng mã tham chiếu» (R-08-03-19).</summary>
    public bool ConfirmDuplicateRef { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-03-22).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-03-21).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

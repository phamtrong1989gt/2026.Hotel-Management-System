using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Thanh toán các bill còn số dư của đơn (POST PostPaymentAllBills; K15 điểm vào <c>M08-F03-PAY_ALL_BILLS</c>, F-08-03 R-08-03-28…31, M12): MỘT giao dịch ghi nhiều dòng, mỗi bill MỘT dòng đưa bill về ĐÚNG 0
/// (dư dương: Payment bằng số dư; dư âm: Refund bằng |số dư|). Nguyên tử: một bill vướng ⇒ không ghi dòng nào. Khoá <c>Reservation</c> ĐỘC QUYỀN. Hành động nhạy cảm (<c>default: deny</c>).
/// </summary>
public class PostFolioPaymentAllBillsCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Dịch vụ Payment cho bill dư dương (bắt buộc khi có bill dư dương).</summary>
    public int? PaymentServiceId { get; set; }

    /// <summary>Dịch vụ Refund cho bill dư âm (bắt buộc khi có bill dư âm).</summary>
    public int? RefundServiceId { get; set; }

    /// <summary>Mã tham chiếu dùng chung (1..50; bắt buộc khi một dịch vụ dùng có cờ <c>RequirePaymentRef</c>).</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Người dùng đã xác nhận cảnh báo mềm «trùng mã tham chiếu».</summary>
    public bool ConfirmDuplicateRef { get; set; }

    /// <summary>Các bill cần thanh toán kèm số dư kỳ vọng (BẮT BUỘC, 1..200, mỗi bill MỘT cặp — R-08-03-29, R-08-03-30).</summary>
    public List<FolioExpectedBill>? ExpectedBillBalances { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp.</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh «Chia cho các phòng» (POST SplitPayment; F-08-05 R-08-05-27…36): tách MỘT phiếu Thanh toán / Đặt cọc đang hiệu lực thành nhiều phần ở các bill khác của cùng đơn.
/// Phần không chia ở lại bill cũ; tổng các phần bằng đúng phiếu gốc; ngày, ca, hình thức, mã tham chiếu giữ nguyên. Quyền <c>MoveTransaction</c> (tiền không vào / ra, chỉ đổi chỗ đứng).
/// </summary>
public class SplitFolioPaymentCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Phiếu cần chia.</summary>
    [Required(ErrorMessage = "Vui lòng chọn phiếu cần chia")]
    public int? TransactionId { get; set; }

    /// <summary>Các phần chuyển đi (1..50; mỗi bill một phần).</summary>
    public List<SplitFolioPart>? Parts { get; set; }

    /// <summary>Folio của phiếu lúc người dùng mở hộp (0 = sổ quỹ chung) — lệch ⇒ <c>ERR-STATE</c>. Trống = không kiểm.</summary>
    public int? ExpectedFolioKey { get; set; }

    /// <summary>Trang của phiếu lúc người dùng mở hộp — lệch ⇒ <c>ERR-STATE</c>. Trống = không kiểm.</summary>
    public int? ExpectedPage { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp.</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

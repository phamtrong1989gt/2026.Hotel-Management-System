using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh THỬ LẠI các dòng Lỗi của MỘT lô (M06-F11-RETRY, R-06-11-32): lệnh mới, <c>RequestId</c> mới, cập nhật CHÍNH lô đó.</summary>
public class ReservationBatchRetryCommand
{
    /// <summary>Lô.</summary>
    public int BatchId { get; set; }

    /// <summary>Đã xác nhận khối cảnh báo mới của lần xem trước lại (R-06-11-31).</summary>
    public bool AcknowledgedWarnings { get; set; }

    /// <summary>Mã chống lặp của lần Thử lại.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

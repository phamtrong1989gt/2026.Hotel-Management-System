using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh XÁC NHẬN VÀ CHẠY lô (M06-F11-RUN, M06-F12-APPLY): tạo <c>BatchOperation</c> lúc xác nhận (A-137 mục 3) rồi chạy từng dòng một giao dịch gọi lệnh đơn lẻ.</summary>
public class ReservationBatchRunCommand : ReservationBatchPreviewCommand
{
    /// <summary>Đã tích «Tôi đã đọc N cảnh báo» (R-06-11-23).</summary>
    public bool AcknowledgedWarnings { get; set; }

    /// <summary>Mã chống lặp của lô — sinh MỘT lần khi mở hộp (R-06-11-25).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(60, ErrorMessage = "Mã yêu cầu tối đa 60 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

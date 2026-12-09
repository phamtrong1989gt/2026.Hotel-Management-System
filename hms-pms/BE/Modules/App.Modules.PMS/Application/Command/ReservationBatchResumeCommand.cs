using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh TIẾP TỤC lô Dừng do <c>ERR-DAY</c> (M06-F11-RESUME, R-06-11-29): người dùng đã xác nhận ngày hệ thống mới; chỉ chạy dòng chưa có kết quả.</summary>
public class ReservationBatchResumeCommand
{
    /// <summary>Lô.</summary>
    public int BatchId { get; set; }

    /// <summary>Ngày hệ thống MỚI người dùng đã thấy (<c>yyyy-MM-dd</c>); lệch ngày hiện tại ⇒ từ chối.</summary>
    [Required(ErrorMessage = "Chưa xác nhận ngày hệ thống mới")]
    public string? ConfirmedDate { get; set; }

    /// <summary>Mã chống lặp của lần Tiếp tục.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Rút yêu cầu đóng ca (POST WithdrawClose; K28; R-10-02-29): chỉ chủ ca của ca PendingClose.</summary>
public class WithdrawShiftCloseCommand
{
    /// <summary>Lý do rút — bắt buộc 1–500 ký tự sau khi bỏ khoảng trắng đầu cuối.</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? WithdrawReason { get; set; }

    /// <summary>Mã chống gửi trùng (R-10-02-34).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

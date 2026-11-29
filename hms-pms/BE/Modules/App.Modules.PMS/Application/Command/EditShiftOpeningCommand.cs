using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Sửa tiền đầu ca (POST EditOpening; không là key; R-10-01-25…28): chỉ chủ ca, ca còn Open; ghi đúng MỘT dòng <c>ShiftOpeningEdit</c>.</summary>
public class EditShiftOpeningCommand
{
    /// <summary>Tiền đầu ca mới — số nguyên đồng từ 0, tối đa 13 chữ số, khác số hiện tại (R-10-01-26).</summary>
    public decimal? NewOpeningCash { get; set; }

    /// <summary>Lý do sửa — bắt buộc 1–500 ký tự sau khi bỏ khoảng trắng đầu cuối (R-10-01-26).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? EditReason { get; set; }

    /// <summary>Mã chống gửi trùng (R-10-01-20).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

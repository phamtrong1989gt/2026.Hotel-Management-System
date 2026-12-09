using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K34 «Xác nhận» / K35 «Từ chối» khoản Chi (POST Confirm / Reject — DÙNG CHUNG, hướng do endpoint quyết; R-10-08-15…17): người thực hiện khác người chi; ghi chú bắt buộc 1–500 sau khi cắt (đếm ở dịch vụ, không <c>[MaxLength]</c> — Q2).</summary>
public class DecideShiftCashMovementCommand
{
    /// <summary>Mã khoản Chi đang Chờ xác nhận.</summary>
    public int? MovementId { get; set; }

    /// <summary>Ghi chú xác nhận / lý do từ chối (R-10-08-16).</summary>
    public string? DecisionNote { get; set; }

    /// <summary>Mã ý định do giao diện sinh MỘT lần (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

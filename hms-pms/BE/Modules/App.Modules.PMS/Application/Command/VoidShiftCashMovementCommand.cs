using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K33 «Huỷ khoản» (POST Void; R-10-08-12…14): chỉ chủ ca, ca Open, khoản chưa huỷ và không Bị từ chối; lý do huỷ bắt buộc 1–500 sau khi cắt (đếm ở dịch vụ, không <c>[MaxLength]</c> — Q2).</summary>
public class VoidShiftCashMovementCommand
{
    /// <summary>Mã khoản cần huỷ.</summary>
    public int? MovementId { get; set; }

    /// <summary>Lý do huỷ (R-10-08-12).</summary>
    public string? VoidReason { get; set; }

    /// <summary>Mã ý định do giao diện sinh MỘT lần (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

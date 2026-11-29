using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa cấu hình (PUT Edit; R-09-04-9, -10, -16, -23): trường chung + <see cref="Id"/>, <see cref="IsActive"/>, <see cref="EffectiveTo"/>, mốc đối chiếu và cờ xác nhận.
/// [Rule] <see cref="IsActive"/> / <see cref="ExpectedIsActive"/> nullable + bắt buộc: client bỏ trường không lặng lẽ tắt dòng. <see cref="EffectiveTo"/> / <see cref="ExpectedEffectiveTo"/> trống = để trống — giao diện LUÔN gửi.
/// </summary>
public class EditEInvoiceProviderCommand : EInvoiceProviderCommandBase
{
    /// <summary>Id dòng cấu hình.</summary>
    public int Id { get; set; }

    /// <summary>Đang hoạt động.</summary>
    [Required(ErrorMessage = "Đang hoạt động không được để trống")]
    public bool? IsActive { get; set; }

    /// <summary>Hiệu lực đến (trống = đang mở).</summary>
    public DateTime? EffectiveTo { get; set; }

    /// <summary><c>IsActive</c> lúc mở hộp — lệch ⇒ ERR-STATE.</summary>
    [Required(ErrorMessage = "Trạng thái lúc mở hộp không được để trống")]
    public bool? ExpectedIsActive { get; set; }

    /// <summary><c>EffectiveTo</c> lúc mở hộp — lệch (dòng bị đóng giữa chừng) ⇒ ERR-STATE.</summary>
    public DateTime? ExpectedEffectiveTo { get; set; }

    /// <summary>Đã xác nhận xoá giá trị khoá của cấu hình đã có hoá đơn dùng (R-09-04-10); thiếu = chưa.</summary>
    public bool? ConfirmRemoveValues { get; set; }
}

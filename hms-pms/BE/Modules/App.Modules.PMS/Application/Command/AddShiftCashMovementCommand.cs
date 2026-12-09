using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh K32 «Ghi khoản» (POST Add; F-10-08 R-10-08-2…11, 22): MỘT khoản Nộp két hoặc Chi tiền mặt vào ca Open của CHÍNH người dùng. KHÔNG có <c>HotelId</c> / <c>ShiftId</c> / <c>ApprovalStatus</c> (máy chủ gán).
/// Lý do / Người nhận KHÔNG mang <c>[MaxLength]</c> (dev chốt Q2 vòng sửa #27): độ dài đếm SAU khi cắt khoảng trắng ở dịch vụ (R-10-08-5 / 6). <see cref="Type"/> nullable + <c>[Required]</c> (bài học #13); <see cref="Amount"/> nullable, KHÔNG <c>[Required]</c> để dịch vụ trả đúng câu R-10-08-4 dưới ô.
/// </summary>
public class AddShiftCashMovementCommand
{
    /// <summary>Loại khoản theo nút đã bấm: 0 Nộp két · 1 Chi tiền mặt (ngoài 0, 1 ⇒ TYPE_INVALID).</summary>
    [Required(ErrorMessage = "Loại khoản không hợp lệ.")]
    public EShiftCashMovementType? Type { get; set; }

    /// <summary>Số tiền — số nguyên đồng từ 1, tối đa 13 chữ số (R-10-08-4).</summary>
    public decimal? Amount { get; set; }

    /// <summary>Lý do — bắt buộc, 1–500 ký tự sau khi cắt (R-10-08-5).</summary>
    public string? Reason { get; set; }

    /// <summary>Người nhận — CHỈ khoản Nộp két, không bắt buộc, ≤ 200 sau khi cắt; trống ⇒ NULL; gửi kèm khoản Chi ⇒ từ chối (R-10-08-6).</summary>
    public string? Recipient { get; set; }

    /// <summary>Mã ý định do giao diện sinh MỘT lần (DC-08, R-10-08-22).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

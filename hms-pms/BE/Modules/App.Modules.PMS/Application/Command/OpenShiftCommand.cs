using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Mở ca (POST Open; K26 <c>OpenShift</c>; R-10-01-1…22). <c>HotelId</c> và <c>UserId</c> KHÔNG có trong lệnh (khách sạn suy từ vai trò, chủ ca là người đăng nhập — R-10-01-3 / 4); <c>SuggestedOpeningCash</c> do máy chủ tự tính (R-10-01-13).
/// <c>RequestId</c> sinh MỘT lần theo ý định (FE <c>request-intent.util.ts</c>, bài học #22).
/// </summary>
public class OpenShiftCommand
{
    /// <summary>Tiền mặt đầu ca — số nguyên đồng từ 0, tối đa 13 chữ số (R-10-01-8); null = thiếu.</summary>
    public decimal? OpeningCash { get; set; }

    /// <summary>Lý do khi tiền đầu ca khác số bàn giao (R-10-01-12), tối đa 500 ký tự.</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? OpeningReason { get; set; }

    /// <summary>Ghi chú (tuỳ chọn), tối đa 500 ký tự (R-10-01-22).</summary>
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? OpenNote { get; set; }

    /// <summary>Ca định nghĩa chọn lúc mở (tuỳ chọn; cùng khách sạn, đang dùng — R-10-01-16).</summary>
    public int? ShiftDefinitionId { get; set; }

    /// <summary>Mã chống gửi trùng do giao diện sinh (R-10-01-20).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

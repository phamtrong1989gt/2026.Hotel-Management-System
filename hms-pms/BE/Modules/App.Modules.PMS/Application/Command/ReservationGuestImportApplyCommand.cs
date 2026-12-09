using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh ÁP DỤNG nhập danh sách khách (M06-F13-APPLY, R-06-13-14 / 15 / 21): chính sách trùng bắt buộc, KHÔNG mặc định; tệp lớn hơn CF-10 dòng tự chia nhiều lô.</summary>
public class ReservationGuestImportApplyCommand
{
    /// <summary>Đơn đặt phòng.</summary>
    public int ReservationId { get; set; }

    /// <summary>Khoá tệp tạm.</summary>
    [Required(ErrorMessage = "Chưa tải tệp lên")]
    [MaxLength(64, ErrorMessage = "Khoá tệp không hợp lệ")]
    public string FileKey { get; set; } = string.Empty;

    /// <summary>Chính sách trùng (bắt buộc — POLICY_REQUIRED).</summary>
    public ECustomerDuplicatePolicy? DuplicatePolicy { get; set; }

    /// <summary>Mã chống lặp của lần xác nhận (sinh MỘT lần khi mở hộp nhập).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(60, ErrorMessage = "Mã yêu cầu tối đa 60 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Lưu tham số kiểm soát ca (POST SaveSetting; F-10-06, không là key): sáu giá trị lưu CHUNG một lượt (R-10-06-11). Ba công tắc «Dùng ngưỡng / hạn mức / giới hạn đếm lại» KHÔNG gửi — giá trị trống = tắt (R-10-06-10).
/// CF-24 và CF-44 là bool BẮT BUỘC (nullable + <c>[Required]</c> — bài học #13: client bỏ trường không được lặng lẽ tắt cờ).
/// </summary>
public class SaveShiftSettingCommand
{
    /// <summary>CF-05: số nguyên từ 0, tối đa 13 chữ số; trống = tắt (R-10-06-4).</summary>
    public decimal? DifferenceThreshold { get; set; }

    /// <summary>CF-19: số nguyên từ 0, tối đa 13 chữ số; trống = tắt (R-10-06-5).</summary>
    public decimal? PayoutApprovalLimit { get; set; }

    /// <summary>CF-20: 0..99; trống = không giới hạn (R-10-06-6).</summary>
    public int? MaxRecountCount { get; set; }

    /// <summary>CF-24 (bắt buộc).</summary>
    [Required(ErrorMessage = "Vui lòng chọn cho phép ca của người khác kéo qua đóng ngày hay không.")]
    public bool? AllowOtherShiftCarryOver { get; set; }

    /// <summary>CF-44 (bắt buộc).</summary>
    [Required(ErrorMessage = "Vui lòng chọn dùng một két chung hay không.")]
    public bool? SharedCashDrawer { get; set; }

    /// <summary>CF-45: 1..168 giờ; trống = 24 (R-10-06-9).</summary>
    public int? MaxShiftHours { get; set; }

    /// <summary><c>UpdatedDate</c> của dòng lúc mở màn (trống khi chưa có dòng) — so để chống ghi đè (R-10-06-13). FE gửi lại NGUYÊN CHUỖI đã nhận.</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-10-06-14).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

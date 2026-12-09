using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Đóng ngày (POST CloseDay; K23 <c>CloseDay</c>; F-11-02 R-11-02-28…48). <c>HotelId</c> / <c>UserId</c> KHÔNG có (máy chủ gán — H1). <see cref="ExpectedDate"/> là ngày hệ thống người dùng thấy lúc mở màn
/// (thiếu ⇒ <c>ERR-INPUT</c>, R-11-02-30 — nên KHÔNG <c>[Required]</c>); <see cref="RequestId"/> sinh MỘT lần khi mở hộp xác nhận (bài học #22).
/// </summary>
public class CloseDayCommand
{
    /// <summary>Ngày hệ thống mong đợi (D).</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng do giao diện sinh (R-11-02-32).</summary>
    [Required(ErrorMessage = "Mã lệnh không hợp lệ")]
    [MaxLength(64, ErrorMessage = "Mã lệnh tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Ghi chú tuỳ chọn — tối đa 500 ký tự đo SAU khi bỏ khoảng trắng (R-11-02-29; máy chủ kiểm).</summary>
    public string? Note { get; set; }

    /// <summary>Lý do cho từng mã kiểm có vướng mức Cảnh báo cần lý do (khoá là mã kiểm <c>NA-nn</c>, R-11-02-28).</summary>
    public List<NightAuditCheckReasonItem>? CheckReasons { get; set; }
}

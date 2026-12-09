using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Mở lại ngày (POST ReopenDay; K24 <c>ReopenDay</c>; F-11-03 R-11-03-9, 20…31). <see cref="ExpectedDate"/> / <see cref="ExpectedLogId"/> là ngày hệ thống và Id dòng nhật ký mới nhất người dùng thấy
/// (thiếu ⇒ câu riêng của R-11-03-23 — nên KHÔNG <c>[Required]</c>); <see cref="Note"/> là lý do bắt buộc 1–500 ký tự sau khi bỏ khoảng trắng.
/// </summary>
public class ReopenDayCommand
{
    /// <summary>Ngày hệ thống mong đợi (D').</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Id dòng nhật ký mới nhất người dùng thấy.</summary>
    public int? ExpectedLogId { get; set; }

    /// <summary>Mã chống gửi trùng do giao diện sinh (R-11-03-22).</summary>
    [Required(ErrorMessage = "Mã lệnh không hợp lệ")]
    [MaxLength(64, ErrorMessage = "Mã lệnh tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Lý do mở lại ngày (bắt buộc, máy chủ kiểm sau khi cắt).</summary>
    public string? Note { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Sửa ngày hệ thống (POST SetDate; K25 <c>SetSystemDate</c>; F-11-05 R-11-05-18…27, TX-18). <see cref="NewDate"/> / <see cref="ExpectedDate"/> / <see cref="ExpectedLogId"/> KHÔNG <c>[Required]</c>
/// (thiếu ⇒ câu riêng của R-11-05-22; <see cref="ExpectedLogId"/> trống HỢP LỆ khi khách sạn chưa có dòng nhật ký — R-11-05-19); <see cref="Note"/> là lý do bắt buộc 1–500 ký tự sau khi bỏ khoảng trắng.
/// </summary>
public class SetDateCommand
{
    /// <summary>Ngày mới N.</summary>
    public DateTime? NewDate { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy (D).</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Id dòng nhật ký mới nhất người dùng thấy (trống khi chưa có dòng nào).</summary>
    public int? ExpectedLogId { get; set; }

    /// <summary>Mã chống gửi trùng do giao diện sinh (R-11-05-20).</summary>
    [Required(ErrorMessage = "Mã lệnh không hợp lệ")]
    [MaxLength(64, ErrorMessage = "Mã lệnh tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Lý do sửa ngày hệ thống (bắt buộc, máy chủ kiểm sau khi cắt).</summary>
    public string? Note { get; set; }
}

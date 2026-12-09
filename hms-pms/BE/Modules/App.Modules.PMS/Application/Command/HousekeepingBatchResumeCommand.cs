using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh «Tiếp tục» lô Dừng do ERR-DAY (POST BatchResume — M4; F-05-03 R-05-03-21): ngày hệ thống MỚI người dùng đã xem lúc xác nhận.</summary>
public class HousekeepingBatchResumeCommand
{
    /// <summary>Mã của lệnh Tiếp tục (mới mỗi lần xác nhận).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã ý định gốc của lô.</summary>
    [Required(ErrorMessage = "Thiếu mã của lô")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string BatchRequestId { get; set; } = string.Empty;

    /// <summary>Ngày hệ thống mới đọc lúc xác nhận (M4).</summary>
    [Required(ErrorMessage = "Thiếu ngày hệ thống của lần xác nhận")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Giá trị đang hiện của các dòng «Chưa xử lý (ERR-DAY)».</summary>
    public List<HousekeepingBatchRowCommand> Items { get; set; } = [];
}

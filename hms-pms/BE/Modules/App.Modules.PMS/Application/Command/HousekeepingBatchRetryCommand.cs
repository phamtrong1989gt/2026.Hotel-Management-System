using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh «Thử lại dòng lỗi» (POST BatchRetry; F-05-03 R-05-03-19, -20): <c>RequestId</c> MỚI + mã ý định gốc của lô + giá trị đang hiện của các dòng Lỗi.</summary>
public class HousekeepingBatchRetryCommand
{
    /// <summary>Mã của lệnh Thử lại (mới mỗi lần bấm Thử lại — R-05-03-20).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Mã ý định gốc của lô (lệnh BatchUpdate).</summary>
    [Required(ErrorMessage = "Thiếu mã của lô")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string BatchRequestId { get; set; } = string.Empty;

    /// <summary>Giá trị đang hiện của các dòng (dòng không gửi ⇒ coi giá trị mong đợi = trạng thái đọc lúc chạy).</summary>
    public List<HousekeepingBatchRowCommand> Items { get; set; } = [];
}

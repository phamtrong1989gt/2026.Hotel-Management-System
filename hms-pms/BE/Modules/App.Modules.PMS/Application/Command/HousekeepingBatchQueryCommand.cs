using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc bảng kết quả gộp của MỘT ý định lô (GET GetBatch).</summary>
public class HousekeepingBatchQueryCommand
{
    /// <summary>Mã ý định gốc của lô.</summary>
    [Required(ErrorMessage = "Thiếu mã của lô")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}

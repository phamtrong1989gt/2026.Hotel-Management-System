using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Gửi lại tới địa chỉ khác (K74, M4 — F-14-04 R-14-04-36, 37, 42): địa chỉ mới (đúng dạng kênh dòng nguồn) + lý do (CHỈ vào nhật ký lõi, không lưu ở NotificationLog).</summary>
public class NotificationResendOtherCommand
{
    /// <summary>Mã ý định thao tác (≤ 64).</summary>
    public string? RequestId { get; set; }

    /// <summary>Dòng nhật ký nguồn.</summary>
    [Required(ErrorMessage = NotificationLogRules.MsgLogIdRequired)]
    public int? LogId { get; set; }

    /// <summary>Địa chỉ mới (≤ 200).</summary>
    public string? NewAddress { get; set; }

    /// <summary>Lý do (1…500, không email / 9 chữ số liên tiếp).</summary>
    public string? Reason { get; set; }
}

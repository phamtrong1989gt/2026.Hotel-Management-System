using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Gửi lại (K74, M3 — F-14-04 R-14-04-35, 38…41): dòng nguồn + mã ý định thao tác (CommandRequest — lessons #22).</summary>
public class NotificationResendCommand
{
    /// <summary>Mã ý định thao tác (≤ 64).</summary>
    public string? RequestId { get; set; }

    /// <summary>Dòng nhật ký nguồn.</summary>
    [Required(ErrorMessage = NotificationLogRules.MsgLogIdRequired)]
    public int? LogId { get; set; }
}

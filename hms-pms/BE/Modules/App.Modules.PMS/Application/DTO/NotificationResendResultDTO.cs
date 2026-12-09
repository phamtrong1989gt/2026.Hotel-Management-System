namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả K74 (ICommandRequestResult — RequestId, lessons #22): mã kết quả, dòng mới, trạng thái dòng mới.</summary>
public class NotificationResendResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <summary>Dòng nhật ký mới.</summary>
    public int? NewLogId { get; set; }

    /// <summary>Trạng thái dòng mới (1 Sent, 2 Failed, 4 Bounced).</summary>
    public byte? NewStatus { get; set; }
}

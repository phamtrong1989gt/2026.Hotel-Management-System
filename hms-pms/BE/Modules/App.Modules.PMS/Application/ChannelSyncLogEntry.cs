using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Một lượt việc cần ghi vào nhật ký Hotel Link.</summary>
public sealed record ChannelSyncLogEntry
{
    public EChannelSyncOp Operation { get; init; }

    public EChannelSyncResult Result { get; init; }

    /// <summary>Khoảng ngày + số loại phòng, mã đơn kênh, hoặc tên việc.</summary>
    public string Scope { get; init; } = string.Empty;

    public int ItemCount { get; init; }

    public string? ErrorCode { get; init; }

    public string? Message { get; init; }

    public string? RequestPayload { get; init; }

    public string? ResponsePayload { get; init; }

    public int DurationMs { get; init; }

    /// <summary>true = lượt tự động (người thực hiện 0).</summary>
    public bool Automatic { get; init; }
}

using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Bộ phát giả: ghi EV-10 / EV-11 / EV-23 kèm cờ «đang trong giao dịch»; <see cref="Fail"/> giả bên nhận lỗi (TX-08 phải rollback);
/// <see cref="Inner"/> (tuỳ chọn) chuyển tiếp sang bộ phát THẬT sau khi ghi (test hành vi bên nhận với đúng token của nơi phát).
/// </summary>
public sealed class RecordingNightAuditPublisher : IEventPublisher
{
    private readonly Func<bool> _inTransaction;

    /// <summary>Tạo bộ phát.</summary>
    /// <param name="inTransaction">Có đang trong giao dịch không.</param>
    public RecordingNightAuditPublisher(Func<bool> inTransaction) => _inTransaction = inTransaction;

    /// <summary>Các sự kiện đã phát.</summary>
    public List<(object Event, bool InTransaction)> Events { get; } = [];

    /// <summary>Token nhận được ở từng lần phát (đúng thứ tự <see cref="Events"/>).</summary>
    public List<CancellationToken> Tokens { get; } = [];

    /// <summary>Giả bên nhận EV-10 / EV-11 lỗi.</summary>
    public bool Fail { get; set; }

    /// <summary>Bộ phát thật nhận tiếp sự kiện sau khi ghi (null = chỉ ghi).</summary>
    public IEventPublisher? Inner { get; set; }

    /// <inheritdoc />
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        Events.Add((@event, _inTransaction()));
        Tokens.Add(ct);
        if (Fail && @event is not NightAuditCloseFailedEvent)
            throw new InvalidOperationException("bên nhận lỗi (thử)");
        if (Inner is not null)
            await Inner.PublishAsync(@event, ct);
    }
}

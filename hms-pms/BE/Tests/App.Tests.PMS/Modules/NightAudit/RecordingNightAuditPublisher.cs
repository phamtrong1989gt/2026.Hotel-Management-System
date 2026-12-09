using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Bộ phát giả: ghi EV-10 / EV-11 / EV-23 kèm cờ «đang trong giao dịch»; <see cref="Fail"/> giả bên nhận lỗi (TX-08 phải rollback).</summary>
public sealed class RecordingNightAuditPublisher : IEventPublisher
{
    private readonly Func<bool> _inTransaction;

    /// <summary>Tạo bộ phát.</summary>
    /// <param name="inTransaction">Có đang trong giao dịch không.</param>
    public RecordingNightAuditPublisher(Func<bool> inTransaction) => _inTransaction = inTransaction;

    /// <summary>Các sự kiện đã phát.</summary>
    public List<(object Event, bool InTransaction)> Events { get; } = [];

    /// <summary>Giả bên nhận EV-10 / EV-11 lỗi.</summary>
    public bool Fail { get; set; }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        Events.Add((@event, _inTransaction()));
        return Fail && @event is not NightAuditCloseFailedEvent ? throw new InvalidOperationException("bên nhận lỗi (thử)") : Task.CompletedTask;
    }
}

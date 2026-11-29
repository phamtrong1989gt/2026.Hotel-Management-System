using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Cổng sự kiện giả: ghi lại EV-22 đã phát; <see cref="Fail"/> để dựng bên nhận từ chối.</summary>
public sealed class TicketPriceForHourRecordingPublisher : IEventPublisher
{
    /// <summary>Sự kiện đã phát.</summary>
    public List<RatePriceChangedEvent> Events { get; } = [];

    /// <summary>Bật để lần phát ném lỗi.</summary>
    public bool Fail { get; set; }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        if (@event is RatePriceChangedEvent changed)
            Events.Add(changed);
        return Fail ? throw new InvalidOperationException("Bên nhận từ chối") : Task.CompletedTask;
    }
}

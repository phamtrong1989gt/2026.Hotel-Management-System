using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>Bộ phát sự kiện GIẢ: ghi lại MỌI sự kiện (EV-16 / EV-26 …) theo thứ tự phát, không gọi bên nhận.</summary>
public sealed class RecordingHousekeepingEventPublisher : IEventPublisher
{
    /// <summary>Các sự kiện đã phát.</summary>
    public List<object> Events { get; } = [];

    /// <summary>Các EV-16 đã phát.</summary>
    public List<HousekeepingStatusChangedEvent> StatusChanges => Events.OfType<HousekeepingStatusChangedEvent>().ToList();

    /// <summary>Các EV-26 đã phát.</summary>
    public List<HousekeepingBatchFinishedEvent> BatchFinishes => Events.OfType<HousekeepingBatchFinishedEvent>().ToList();

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        Events.Add(@event);
        return Task.CompletedTask;
    }
}

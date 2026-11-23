using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Room;

/// <summary>Bộ phát sự kiện GIẢ của test: ghi lại các <see cref="RoomChangedEvent"/> (EV-31) theo thứ tự phát để kiểm «phát đúng loại, đúng thứ tự, không phát khi bị chặn» (R-02-05-16/17/18).</summary>
public sealed class RecordingEventPublisher : IEventPublisher
{
    /// <summary>Các sự kiện EV-31 đã phát, theo thứ tự.</summary>
    public List<RoomChangedEvent> Events { get; } = [];

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        if (@event is RoomChangedEvent room)
            Events.Add(room);
        return Task.CompletedTask;
    }
}

using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Cổng sự kiện ghi lại những gì đã phát (EV-29).</summary>
public sealed class RecordingEventPublisher : IEventPublisher
{
    public List<object> Published { get; } = [];

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        Published.Add(@event);
        return Task.CompletedTask;
    }
}

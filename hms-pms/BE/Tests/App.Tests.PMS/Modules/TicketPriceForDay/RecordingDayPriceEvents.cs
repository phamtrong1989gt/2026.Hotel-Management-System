using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Cửa phát sự kiện giả: ghi lại sự kiện; <see cref="Fail"/> bật thì ném như bên nhận từ chối.</summary>
public sealed class RecordingDayPriceEvents : IEventPublisher
{
    public List<RatePriceChangedEvent> Published { get; } = [];

    public bool Fail { get; set; }

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        if (Fail) throw new InvalidOperationException("bên nhận từ chối");
        Published.Add((RatePriceChangedEvent)(object)@event);
        return Task.CompletedTask;
    }
}

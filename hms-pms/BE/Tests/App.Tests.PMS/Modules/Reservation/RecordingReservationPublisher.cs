using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Bộ phát sự kiện GIẢ: ghi lại sự kiện kèm việc phát có TRONG giao dịch hay không (EV-01/02/03/19 phát trong giao dịch, trước commit).</summary>
public sealed class RecordingReservationPublisher : IEventPublisher
{
    private readonly Func<bool> _inTransaction;

    public RecordingReservationPublisher(Func<bool> inTransaction) => _inTransaction = inTransaction;

    public List<(object Event, bool InTransaction)> Published { get; } = [];

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        Published.Add((@event, _inTransaction()));
        return Task.CompletedTask;
    }
}

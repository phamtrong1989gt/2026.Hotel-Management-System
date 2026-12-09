using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Bộ phát sự kiện GIẢ: ghi lại sự kiện kèm việc phát có TRONG giao dịch hay không (EV-01/02/03/19 phát trong giao dịch, trước commit).
/// ĐỢT 3: <see cref="Reject"/> giả lập bên nhận ĐỒNG BỘ từ chối (vd MOD-05 với EV-27) — ném lỗi do hàm trả về sau khi ghi lại sự kiện.</summary>
public sealed class RecordingReservationPublisher : IEventPublisher
{
    private readonly Func<bool> _inTransaction;

    public RecordingReservationPublisher(Func<bool> inTransaction) => _inTransaction = inTransaction;

    public List<(object Event, bool InTransaction)> Published { get; } = [];

    /// <summary>Trả lỗi (khác null) để giả lập bên nhận ném khi nhận sự kiện đó.</summary>
    public Func<object, Exception?>? Reject { get; set; }

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        Published.Add((@event, _inTransaction()));
        if (Reject?.Invoke(@event) is { } error)
            throw error;
        return Task.CompletedTask;
    }
}

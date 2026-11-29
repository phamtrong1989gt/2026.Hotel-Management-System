using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Bộ phát sự kiện giả ghi lại EV-14 và việc nó được phát TRONG hay NGOÀI giao dịch (R-10-02-31).</summary>
public sealed class RecordingShiftPublisher : IEventPublisher
{
    private readonly Func<bool> _inTransaction;

    /// <summary>Tạo bộ phát giả.</summary>
    /// <param name="inTransaction">Có đang trong giao dịch không.</param>
    public RecordingShiftPublisher(Func<bool> inTransaction) => _inTransaction = inTransaction;

    /// <summary>Các EV-14 đã phát kèm cờ «trong giao dịch».</summary>
    public List<(ShiftClosedEvent Event, bool InTransaction)> Events { get; } = [];

    /// <summary>Giả bên nhận lỗi ⇒ giao dịch phải lùi.</summary>
    public bool Fail { get; set; }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        if (@event is ShiftClosedEvent closed)
            Events.Add((closed, _inTransaction()));
        return Fail ? throw new InvalidOperationException("bên nhận lỗi (thử)") : Task.CompletedTask;
    }
}

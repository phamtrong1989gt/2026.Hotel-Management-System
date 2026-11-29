using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Bộ phát sự kiện giả: ghi lại EV-22 nhận được; <see cref="Fail"/> = ném khi phát (đóng vai bên nhận từ chối ⇒ giao dịch ghi phải rollback).</summary>
public sealed class TicketPriceEarlyLateRecordingPublisher : IEventPublisher
{
    /// <summary>Sự kiện giá đã phát (kể cả lần ném).</summary>
    public List<RatePriceChangedEvent> Events { get; } = [];

    /// <summary>Ném lỗi ở lần phát.</summary>
    public bool Fail { get; set; }

    /// <summary>Chỉ ném cho sự kiện thoả điều kiện (một dòng lỗi giữa lô).</summary>
    public Func<RatePriceChangedEvent, bool>? FailWhen { get; set; }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        var changed = @event as RatePriceChangedEvent;
        if (changed != null)
            Events.Add(changed);
        return Fail || (changed != null && FailWhen?.Invoke(changed) == true) ? throw new InvalidOperationException("Bên nhận từ chối") : Task.CompletedTask;
    }
}

using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Cổng phát sự kiện của ca test đợt 2: ghi lại mọi sự kiện rồi (tuỳ chọn) chạy <see cref="OnPublish"/> — bên nhận thật (K56) hoặc ném lỗi để kiểm tính nguyên tử.</summary>
public sealed class DispatchingEventPublisher : IEventPublisher
{
    public List<object> Published { get; } = [];

    public Func<object, Task>? OnPublish { get; set; }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        Published.Add(@event);
        if (OnPublish is { } handler)
            await handler(@event);
    }
}

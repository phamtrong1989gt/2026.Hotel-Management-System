using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>Bộ phát sự kiện GIẢ của test khoá phòng: ghi lại các <see cref="RoomBlockChangedEvent"/> (EV-21) theo thứ tự phát để kiểm «đặt / đóng / gia hạn phát đúng loại, gia hạn đúng MỘT, không phát khi bị chặn / lỗi» (R-02-06-24).</summary>
public sealed class RecordingBlockEventPublisher : IEventPublisher
{
    /// <summary>Các sự kiện EV-21 đã phát, theo thứ tự.</summary>
    public List<RoomBlockChangedEvent> Events { get; } = [];

    /// <summary>Điều kiện NÉM lỗi khi phát (mô phỏng bộ phát hỏng sau lần lưu đầu của một phòng); <c>null</c> = không ném. Sự kiện bị ném KHÔNG được ghi vào <see cref="Events"/>.</summary>
    public Func<RoomBlockChangedEvent, bool>? ThrowWhen { get; set; }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        if (@event is RoomBlockChangedEvent block)
        {
            if (ThrowWhen?.Invoke(block) == true)
                throw new InvalidOperationException("EV-21 lỗi (thử)");
            Events.Add(block);
        }
        return Task.CompletedTask;
    }
}

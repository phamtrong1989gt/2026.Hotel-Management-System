using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Bên nhận EV-18 giả: ghi tên mình vào <see cref="Calls"/> theo thứ tự được gọi, nhớ token; đặt <see cref="Throw"/> để giả lời từ chối / sự cố.</summary>
public sealed class RecordingHotelCreatedHandler(string name, List<string> calls) : IEventHandler<HotelCreatedEvent>
{
    /// <summary>Nhật ký lời gọi dùng chung giữa các bên nhận.</summary>
    public List<string> Calls { get; } = calls;

    /// <summary>Khác null ⇒ ném sau khi ghi lời gọi.</summary>
    public Exception? Throw { get; set; }

    /// <summary>Token của lần gọi gần nhất.</summary>
    public CancellationToken Token { get; private set; }

    /// <inheritdoc />
    public Task HandleAsync(HotelCreatedEvent @event, CancellationToken ct = default)
    {
        Calls.Add($"{name}:{@event.HotelId}");
        Token = ct;
        return Throw is null ? Task.CompletedTask : Task.FromException(Throw);
    }
}

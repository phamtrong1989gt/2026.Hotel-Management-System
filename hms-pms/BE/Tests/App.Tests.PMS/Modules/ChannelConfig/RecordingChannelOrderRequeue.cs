using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.ChannelConfig;

public sealed class RecordingChannelOrderRequeue : IChannelOrderRequeue
{
    public int RoomMapCalls { get; private set; }

    public int DefaultsCalls { get; private set; }

    public Task RequeueMissingRoomMapAsync(CancellationToken ct = default)
    {
        RoomMapCalls++;
        return Task.CompletedTask;
    }

    public Task RequeueMissingDefaultsAsync(CancellationToken ct = default)
    {
        DefaultsCalls++;
        return Task.CompletedTask;
    }
}

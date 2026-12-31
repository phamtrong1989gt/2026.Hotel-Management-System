using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Lượt kéo đơn giả: trả lần lượt các kết quả đã đặt, hết thì giữ kết quả cuối.</summary>
public sealed class StubPullRunner : IChannelPullRunner
{
    private readonly Queue<ChannelPullOutcome> _outcomes;
    private ChannelPullOutcome _last;

    public StubPullRunner(params ChannelPullOutcome[] outcomes)
    {
        _outcomes = new Queue<ChannelPullOutcome>(outcomes);
        _last = outcomes[^1];
    }

    public int Calls { get; private set; }

    public Task<ChannelPullResult> RunAsync(EChannelReceivedVia via, CancellationToken ct = default)
    {
        Calls++;
        if (_outcomes.TryDequeue(out var next))
            _last = next;
        return Task.FromResult(new ChannelPullResult(_last, 0, null));
    }
}

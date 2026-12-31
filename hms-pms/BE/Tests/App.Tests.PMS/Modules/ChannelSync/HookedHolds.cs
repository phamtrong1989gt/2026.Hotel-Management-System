using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Số giữ chỗ của đơn kênh đọc theo trạng thái lúc gọi, rồi chạy <paramref name="after"/> (mô phỏng đơn vào đặt phòng giữa hai lần đọc).</summary>
public sealed class HookedHolds(Func<List<ChannelOrderHold>> read, Func<Task> after) : IChannelOrderHoldView
{
    public async Task<List<ChannelOrderHold>> GetAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var holds = read();
        await after();
        return holds;
    }
}

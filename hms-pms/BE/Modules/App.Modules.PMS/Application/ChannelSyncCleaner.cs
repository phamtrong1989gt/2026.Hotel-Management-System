using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelSyncCleaner"/>: xoá theo lô để không khoá bảng lâu.</summary>
public sealed class ChannelSyncCleaner : IChannelSyncCleaner
{
    public const int QueueDays = 30;
    public const int LogDays = 90;
    public const int BatchSize = 1000;

    private readonly IChannelChangeRepository _changes;
    private readonly IChannelSyncLogRepository _logs;

    public ChannelSyncCleaner(IChannelChangeRepository changes, IChannelSyncLogRepository logs)
    {
        _changes = changes;
        _logs = logs;
    }

    public async Task<int> CleanAsync(DateTime now, CancellationToken ct = default)
    {
        var queueLimit = now.AddDays(-QueueDays);
        var logLimit = now.AddDays(-LogDays);
        var removed = 0;
        while (true)
        {
            var ids = (await _changes.SearchTopAsync(BatchSize, x => (x.Status == EChannelChangeStatus.Done || x.Status == EChannelChangeStatus.Skipped)
                && (x.ProcessedDate ?? x.CreatedDate) < queueLimit, cancellationToken: ct)).Select(x => x.Id).ToList();
            if (ids.Count == 0)
                break;
            removed += await _changes.DeleteWhereAsync(x => ids.Contains(x.Id), ct);
        }

        while (true)
        {
            var ids = (await _logs.SearchTopAsync(BatchSize, x => x.CreatedDate < logLimit, select: x => new ChannelSyncLog { Id = x.Id }, cancellationToken: ct)).Select(x => x.Id).ToList();
            if (ids.Count == 0)
                break;
            removed += await _logs.DeleteWhereAsync(x => ids.Contains(x.Id), ct);
        }

        return removed;
    }
}

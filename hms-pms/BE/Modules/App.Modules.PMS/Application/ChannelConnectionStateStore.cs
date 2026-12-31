using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelConnectionStateStore"/>. Mỗi lần ghi đọc LẠI dòng rồi gỡ theo dõi: hai mốc hạn thuê là concurrency token nên lượt ghi chen ngang được thử lại trên bản mới.
/// Mốc giờ là giờ thật (<c>AppClock.Now</c>): đây là dấu vết vận hành, không phải ngày nghiệp vụ.
/// </summary>
public sealed class ChannelConnectionStateStore : IChannelConnectionStateStore
{
    private const int MaxAttempts = 3;

    private readonly IChannelConnectionStateRepository _states;

    public ChannelConnectionStateStore(IChannelConnectionStateRepository states)
    {
        _states = states;
    }

    public Task<ChannelConnectionState?> GetAsync(CancellationToken ct = default)
        => _states.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);

    public Task<bool> SetAuthAsync(bool ok, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            x.LastAuthOk = ok;
            x.LastAuthAt = AppClock.Now;
            return true;
        }, ct);

    public Task<bool> ResetAuthAsync(bool clearCatalog, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            x.LastAuthOk = null;
            x.LastAuthAt = null;
            if (clearCatalog)
            {
                x.RoomCatalogJson = null;
                x.RoomCatalogAt = null;
            }
            return true;
        }, ct);

    public Task<bool> SetRoomCatalogAsync(string catalogJson, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            x.RoomCatalogJson = catalogJson;
            x.RoomCatalogAt = AppClock.Now;
            return true;
        }, ct);

    public Task<bool> SetFirstLivePullDoneAsync(bool done, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            x.FirstLivePullDone = done;
            return true;
        }, ct);

    public async Task<DateTime?> TryAcquirePushLeaseAsync(TimeSpan duration, CancellationToken ct = default)
    {
        var now = AppClock.Now;
        var until = now.Add(duration);
        return await ChangeAsync(x =>
        {
            if (x.PushLeaseUntil > now)
                return false;
            x.PushLeaseUntil = until;
            return true;
        }, ct) ? until : null;
    }

    public Task<bool> ReleasePushLeaseAsync(DateTime lease, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            if (x.PushLeaseUntil != lease)
                return false;
            x.PushLeaseUntil = null;
            return true;
        }, ct);

    public async Task<DateTime?> TryAcquirePullLeaseAsync(TimeSpan duration, CancellationToken ct = default)
    {
        var now = AppClock.Now;
        var until = now.Add(duration);
        return await ChangeAsync(x =>
        {
            if (x.PullLeaseUntil > now)
                return false;
            x.PullLeaseUntil = until;
            return true;
        }, ct) ? until : null;
    }

    public Task<bool> ReleasePullLeaseAsync(DateTime lease, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            if (x.PullLeaseUntil != lease)
                return false;
            x.PullLeaseUntil = null;
            return true;
        }, ct);

    public async Task<DateTime?> RenewPushLeaseAsync(DateTime lease, TimeSpan duration, CancellationToken ct = default)
    {
        var until = AppClock.Now.Add(duration);
        return await ChangeAsync(x =>
        {
            if (x.PushLeaseUntil != lease)
                return false;
            x.PushLeaseUntil = until;
            return true;
        }, ct) ? until : null;
    }

    public async Task<DateTime?> RenewPullLeaseAsync(DateTime lease, TimeSpan duration, CancellationToken ct = default)
    {
        var until = AppClock.Now.Add(duration);
        return await ChangeAsync(x =>
        {
            if (x.PullLeaseUntil != lease)
                return false;
            x.PullLeaseUntil = until;
            return true;
        }, ct) ? until : null;
    }

    public Task<bool> RecordPushAsync(bool ok, int cells, string? message, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            x.LastPushAt = AppClock.Now;
            x.LastPushOk = ok;
            x.LastPushCells = Math.Max(0, cells);
            x.LastPushMessage = Message(message);
            return true;
        }, ct);

    public Task<bool> RecordPullAsync(DateTime startedAt, bool ok, int newOrders, string? message, CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            var now = AppClock.Now;
            x.LastPullOk = ok;
            x.LastPullMessage = Message(message);
            // LastPullAt / LastPullOrders là của lượt kéo ĐẠT gần nhất: lượt hỏng không đè, để lượt sau lùi đúng từ mốc đó.
            if (ok)
            {
                x.LastPullAt = now;
                x.LastPullOrders = Math.Max(0, newOrders);
            }

            if (newOrders > 0)
                x.LastOrderAt = now;
            if (x.PullRequestedAt <= startedAt)
                x.PullRequestedAt = null;
            return true;
        }, ct);

    public Task<bool> RequestPullAsync(CancellationToken ct = default)
        => ChangeAsync(x =>
        {
            x.PullRequestedAt = AppClock.Now;
            return true;
        }, ct);

    private static string? Message(string? message)
        => HotelLinkRedactor.Redact(message) is { Length: > ChannelConnectionState.MessageMaxLength } text
            ? text[..ChannelConnectionState.MessageMaxLength]
            : HotelLinkRedactor.Redact(message);

    private async Task<bool> ChangeAsync(Func<ChannelConnectionState, bool> change, CancellationToken ct)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var row = await _states.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: false, cancellationToken: ct);
            if (row is null)
                return false;
            try
            {
                if (!change(row))
                    return false;
                row.UpdatedDate = AppClock.Now;
                row.UpdatedUser = 0;   // do hệ thống ghi (A-59)
                await _states.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Có lượt khác vừa giữ / nhả hạn thuê: đọc lại bản mới rồi áp lại.
            }
            finally
            {
                _states.Forget(row);
            }
        }

        return false;
    }
}

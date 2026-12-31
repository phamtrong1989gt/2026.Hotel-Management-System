using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelAutoPush"/>: tới hạn thì giữ lượt, bảo đảm vừa nhận được đơn, lấy hàng đợi theo lô, đẩy qua <see cref="IChannelPushRunner"/>, ghi kết quả từng dòng.
/// Mọi mốc giờ là giờ thật (dấu vết vận hành); khoảng đêm theo NGÀY HỆ THỐNG.
/// </summary>
public sealed class ChannelAutoPush : IChannelAutoPush
{
    public const int BatchSize = 500;

    public static readonly TimeSpan PullGrace = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan RunLimit = TimeSpan.FromMinutes(8);

    // Nhịp hẹn giờ lệch vài giây ⇒ «mỗi 5 phút» không được thành 6 phút.
    private static readonly TimeSpan Slack = TimeSpan.FromSeconds(30);

    private const int ErrorMessageMaxLength = 200;

    private readonly IChannelLinkSettingsReader _settings;
    private readonly IChannelConnectionStateStore _states;
    private readonly IChannelChangeRepository _changes;
    private readonly IChannelRoomMapRepository _maps;
    private readonly ITimeSystemView _timeSystem;
    private readonly IChannelPullRunner _pull;
    private readonly IChannelPushRunner _push;
    private readonly IHotelLinkClock _clock;
    private readonly IClock _today;

    public ChannelAutoPush(IChannelLinkSettingsReader settings, IChannelConnectionStateStore states, IChannelChangeRepository changes, IChannelRoomMapRepository maps,
        ITimeSystemView timeSystem, IChannelPullRunner pull, IChannelPushRunner push, IHotelLinkClock clock, IClock today)
    {
        _settings = settings;
        _states = states;
        _changes = changes;
        _maps = maps;
        _timeSystem = timeSystem;
        _pull = pull;
        _push = push;
        _clock = clock;
        _today = today;
    }

    public async Task<ChannelAutoPushResult> RunAsync(DateTime now, DateTime? pullFailingSince, CancellationToken ct = default)
    {
        var settings = await _settings.ReadAsync(ct);
        if (settings is null || !settings.Active || !settings.Configured || !settings.PushEnabled)
            return ChannelAutoPushResult.Idle;
        if (await _states.GetAsync(ct) is not { } state || state.LastAuthOk == false)
            return ChannelAutoPushResult.Idle;
        if (state.LastPushAt is { } last && now - last < TimeSpan.FromMinutes(Math.Max(1, settings.PushIntervalMinutes)) - Slack)
            return ChannelAutoPushResult.Idle;
        if ((await _maps.GetAllAsync(x => x.Id > 0, ct)).Count == 0)
            return ChannelAutoPushResult.Idle;

        var deadline = _clock.Now + RunLimit;
        var lease = await _states.TryAcquirePushLeaseAsync(ChannelPushRunner.LeaseDuration, ct);
        if (lease is null)
            return ChannelAutoPushResult.Idle;
        var held = lease.Value;
        try
        {
            if (settings.Mode != EChannelMode.Live)
            {
                await SkipAllAsync(now, ct);
                return new ChannelAutoPushResult(true, false, 0, true);
            }

            if (await _timeSystem.GetAsync(ct) is not { } system)
                return ChannelAutoPushResult.Idle;
            var today = ChannelPushRules.PushStart(system.Date, _today.Now);
            // Không có dòng tới hạn: không kéo, không gửi, không ghi đè kết quả lượt trước.
            if ((await TakeAsync(now, ct)).Count == 0)
            {
                await HeartbeatAsync(state, ct);
                return new ChannelAutoPushResult(false, false, 0, true);
            }

            // LUÔN kéo đơn ngay trước khi gửi, không phụ thuộc công tắc «Tự kéo đơn» (đó chỉ là lịch kéo định kỳ).
            var pull = (await _pull.RunAsync(EChannelReceivedVia.Schedule, ct)).Outcome;
            if (pull == ChannelPullOutcome.Busy)
                return ChannelAutoPushResult.Idle;
            // Chưa kéo bù xong khi Chạy thật = CHƯA biết đơn.
            var fresh = pull == ChannelPullOutcome.Done && (await _states.GetAsync(ct))?.FirstLivePullDone == true;
            var onlyDecrease = false;
            if (!fresh)
            {
                if (now - (pullFailingSince ?? now) < PullGrace)
                {
                    await _states.RecordPushAsync(false, 0, ChannelPushRules.MsgNoPull, ct);
                    return new ChannelAutoPushResult(false, true, 0, false);
                }

                onlyDecrease = true;
            }

            if (await _states.RenewPushLeaseAsync(held, ChannelPushRunner.LeaseDuration, ct) is not { } renewed)
                return ChannelAutoPushResult.Idle;
            held = renewed;

            var rows = await ClaimAsync(now, DateOnly.FromDateTime(today), settings.PushDays, ct);
            ChannelPushReport? report = null;
            if (rows.Count > 0)
            {
                var targets = rows.SelectMany(x => Nights(x).Select(night => new ChannelPushTarget(x.RoomTypeId, night, null))).Distinct().ToList();
                report = await _push.RunAsync(new ChannelPushRequest
                {
                    Targets = targets, Settings = settings, Lease = held, Automatic = true, OnlyDecrease = onlyDecrease, Deadline = deadline, LeaseRenewed = x => held = x,
                    PullAgain = async token => (await _pull.RunAsync(EChannelReceivedVia.Schedule, token)).Outcome == ChannelPullOutcome.Done,
                }, ct);
                held = report.Lease;
                await FinishAsync(rows, report, now, ct);
                await ResolveFailedAsync(report, DateOnly.FromDateTime(today), settings.PushDays, now, ct);
            }

            var pushed = report?.Count(ChannelCellState.Pushed) ?? 0;
            var rejected = report?.Cells.FirstOrDefault(x => x.State == ChannelCellState.Rejected);
            var decreaseOnly = onlyDecrease || report?.DecreaseOnly == true;
            var outstanding = await OutstandingAsync(ct);
            var ok = rejected is null && report?.Stop is null or ChannelPushStop.None or ChannelPushStop.Timeout && !decreaseOnly && outstanding is null;
            var message = report?.Message ?? rejected?.Message ?? (decreaseOnly ? ChannelPushRules.MsgDecreaseOnly : outstanding?.LastErrorMessage);
            await _states.RecordPushAsync(ok, pushed, message, ct);
            return new ChannelAutoPushResult(true, onlyDecrease, pushed, ok);
        }
        finally
        {
            await _states.ReleasePushLeaseAsync(held, CancellationToken.None);
        }
    }

    /// <summary>Dòng Lỗi, hoặc dòng Chờ đã thử hỏng, mới nhất — còn thì thẻ số vẫn đỏ.</summary>
    private async Task<ChannelChange?> OutstandingAsync(CancellationToken ct)
        => (await _changes.SearchTopAsync(1, x => x.Status == EChannelChangeStatus.Failed || (x.Status == EChannelChangeStatus.Pending && x.Attempts > 0),
            q => q.OrderByDescending(x => x.UpdatedDate).ThenByDescending(x => x.Id), cancellationToken: ct)).FirstOrDefault();

    /// <summary>Nhịp không có việc: chỉ đóng mốc «vừa chạy»; còn lỗi tồn thì giữ đỏ, không thì giữ nguyên kết quả cũ.</summary>
    private async Task HeartbeatAsync(ChannelConnectionState state, CancellationToken ct)
    {
        if (await OutstandingAsync(ct) is { } outstanding)
            await _states.RecordPushAsync(false, state.LastPushCells ?? 0, outstanding.LastErrorMessage ?? state.LastPushMessage, ct);
        else if (state.LastPushOk is { } ok)
            await _states.RecordPushAsync(ok, state.LastPushCells ?? 0, state.LastPushMessage, ct);
    }

    /// <summary>Dòng Lỗi được khép khi mọi đêm còn đẩy được của nó vừa gửi / khớp, hoặc đã qua hết.</summary>
    private async Task ResolveFailedAsync(ChannelPushReport report, DateOnly today, int pushDays, DateTime now, CancellationToken ct)
    {
        var end = DateOnly.FromDateTime(ChannelPushRules.PushUntil(today.ToDateTime(TimeOnly.MinValue), pushDays));
        var rows = await _changes.SearchTopAsync(BatchSize, x => x.Status == EChannelChangeStatus.Failed, q => q.OrderBy(x => x.Id), cancellationToken: ct);
        if (rows.Count == 0)
            return;
        var done = report.Cells.Where(x => x.State is ChannelCellState.Pushed or ChannelCellState.Matched).Select(x => (x.RoomTypeId, x.Night)).ToHashSet();
        var closed = false;
        foreach (var row in rows)
        {
            // Chỉ xét đêm trong khoảng đẩy; không còn đêm nào trong khoảng thì cũng khép.
            var covered = Nights(row).Where(x => DateOnly.FromDateTime(x) >= today && DateOnly.FromDateTime(x) <= end).All(x => done.Contains((row.RoomTypeId, x)));
            if (!covered)
                continue;
            Close(row, EChannelChangeStatus.Skipped, ChannelPushRules.CodeResolved, null, now);
            _changes.Update(row);
            closed = true;
        }

        if (closed)
            await _changes.SaveChangesAsync(ct);
    }

    private static IEnumerable<DateTime> Nights(ChannelChange row)
    {
        for (var night = row.DateFrom; night <= row.DateTo; night = night.AddDays(1))
            yield return night.ToDateTime(TimeOnly.MinValue);
    }

    /// <summary>Chạy thử: không đẩy, hàng đợi đang chờ thành Bỏ qua (R-16-04-9).</summary>
    private async Task SkipAllAsync(DateTime now, CancellationToken ct)
    {
        var rows = await TakeAsync(now, ct);
        foreach (var row in rows)
        {
            Close(row, EChannelChangeStatus.Skipped, ChannelPushRules.CodeTest, null, now);
            _changes.Update(row);
        }

        if (rows.Count > 0)
            await _changes.SaveChangesAsync(ct);
    }

    private Task<List<ChannelChange>> TakeAsync(DateTime now, CancellationToken ct)
        => _changes.SearchTopAsync(BatchSize, x => (x.Status == EChannelChangeStatus.Pending && x.NextAttemptAt <= now)
            || (x.Status == EChannelChangeStatus.InProgress && x.LeaseUntil < now),
            q => q.OrderBy(x => x.NextAttemptAt).ThenBy(x => x.DateFrom).ThenBy(x => x.Id), cancellationToken: ct);

    /// <summary>Lấy một lô, bỏ dòng không còn gì để làm, cắt theo [ngày hệ thống, đủ «Số ngày đẩy trước»] và giữ hạn thuê các dòng còn lại.</summary>
    private async Task<List<ChannelChange>> ClaimAsync(DateTime now, DateOnly today, int pushDays, CancellationToken ct)
    {
        var rows = await TakeAsync(now, ct);
        if (rows.Count == 0)
            return rows;
        var mapped = (await _maps.GetAllAsync(x => x.Id > 0, ct)).Select(x => x.RoomTypeId).ToHashSet();
        var end = DateOnly.FromDateTime(ChannelPushRules.PushUntil(today.ToDateTime(TimeOnly.MinValue), pushDays));
        var claimed = new List<ChannelChange>();
        foreach (var row in rows)
        {
            var skip = !mapped.Contains(row.RoomTypeId) ? ChannelPushRules.CodeUnmapped
                : row.DateTo < today ? ChannelPushRules.CodePast
                : row.DateFrom > end ? ChannelPushRules.CodeOutOfRange
                : null;
            if (skip is not null)
            {
                Close(row, EChannelChangeStatus.Skipped, skip, null, now);
            }
            else
            {
                row.DateFrom = row.DateFrom < today ? today : row.DateFrom;
                row.DateTo = row.DateTo > end ? end : row.DateTo;
                row.Status = EChannelChangeStatus.InProgress;
                row.LeaseUntil = now + ChannelPushRunner.LeaseDuration;
                row.UpdatedDate = now;
                claimed.Add(row);
            }

            _changes.Update(row);
        }

        await _changes.SaveChangesAsync(ct);
        return claimed;
    }

    private async Task FinishAsync(List<ChannelChange> rows, ChannelPushReport report, DateTime now, CancellationToken ct)
    {
        var cells = report.Cells.ToDictionary(x => (x.RoomTypeId, x.Night));
        foreach (var row in rows)
        {
            var own = Nights(row).Select(night => cells[(row.RoomTypeId, night)]).ToList();
            var rejected = own.FirstOrDefault(x => x.State == ChannelCellState.Rejected);
            var left = own.FirstOrDefault(x => x.State == ChannelCellState.NotSent);
            // Còn đêm chưa gửi thì xếp lại từ đó, kể cả khi dòng đã có ô bị từ chối (lượt sau sẽ báo lỗi lại).
            if (left is not null)
                Requeue(row, left, report.Stop, now);
            else if (rejected is not null)
                Close(row, EChannelChangeStatus.Failed, HotelLinkErrorKind.VinhVien.Code(), rejected.Message, now);
            else
                Close(row, EChannelChangeStatus.Done, null, null, now);
            _changes.Update(row);
        }

        await _changes.SaveChangesAsync(ct);
    }

    /// <summary>Phần chưa gửi về Chờ; phần đầu đã xong thì bỏ khỏi dòng để lượt sau làm tiếp. Chỉ lỗi tạm mới tính lần thử (R-16-04-7).</summary>
    private static void Requeue(ChannelChange row, ChannelPushCell left, ChannelPushStop stop, DateTime now)
    {
        row.DateFrom = DateOnly.FromDateTime(left.Night);
        row.LeaseUntil = null;
        row.UpdatedDate = now;
        row.Status = EChannelChangeStatus.Pending;
        row.NextAttemptAt = now;
        if (stop != ChannelPushStop.Transient)
            return;

        row.Attempts++;
        row.LastErrorCode = HotelLinkErrorKind.TamThoi.Code();
        row.LastErrorMessage = Cut(left.Message);
        // Lỗi tạm không bao giờ thành Lỗi hẳn: kênh còn giữ số cũ thì còn phải thử.
        row.NextAttemptAt = now + ChannelPushRules.RetryDelay(row.Attempts);
    }

    private static void Close(ChannelChange row, EChannelChangeStatus status, string? code, string? message, DateTime now)
    {
        row.Status = status;
        row.LastErrorCode = code;
        row.LastErrorMessage = Cut(message);
        row.LeaseUntil = null;
        row.ProcessedDate = now;
        row.UpdatedDate = now;
    }

    private static string? Cut(string? text) => text is { Length: > ErrorMessageMaxLength } ? text[..ErrorMessageMaxLength] : text;
}

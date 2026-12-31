using System.Diagnostics;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelPushRunner"/>. Không giữ giao dịch CSDL trong lúc gọi Hotel Link.
/// <para>[Rule] Trước MỖI lần gửi kiểm lại công tắc, chế độ, mã, khoá và hạn thuê (R-16-04-11); số tính SAU khi đã đọc Hotel Link, ngay trước lúc gửi.</para>
/// </summary>
public sealed class ChannelPushRunner : IChannelPushRunner
{
    public static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(10);

    private const string MsgRoomChanged = "Loại phòng vừa đổi ghép, chưa gửi";

    private readonly IChannelRoomNumbers _numbers;
    private readonly IChannelInventoryReader _inventory;
    private readonly IHotelLinkClient _link;
    private readonly IChannelLinkSettingsReader _settings;
    private readonly IChannelConnectionStateStore _states;
    private readonly IChannelSyncLogWriter _syncLog;
    private readonly IChannelSyncLogRepository _logs;
    private readonly IHotelLinkClock _clock;

    public ChannelPushRunner(IChannelRoomNumbers numbers, IChannelInventoryReader inventory, IHotelLinkClient link, IChannelLinkSettingsReader settings,
        IChannelConnectionStateStore states, IChannelSyncLogWriter syncLog, IChannelSyncLogRepository logs, IHotelLinkClock clock)
    {
        _numbers = numbers;
        _inventory = inventory;
        _link = link;
        _settings = settings;
        _states = states;
        _syncLog = syncLog;
        _logs = logs;
        _clock = clock;
    }

    /// <summary>Trạng thái của một lượt đang chạy.</summary>
    private sealed class Run
    {
        public required ChannelPushRequest Request { get; init; }

        public required DateTime Lease { get; set; }

        public bool DecreaseOnly { get; set; }

        public DateTime PulledAt { get; set; }

        public Dictionary<(int RoomTypeId, DateTime Night), ChannelPushCell> Cells { get; } = [];

        public ChannelPushStop Stop { get; set; }

        public string? Message { get; set; }

        public HotelLinkErrorKind? Error { get; set; }

        public string? RejectedMessage { get; set; }

        public int Differing { get; set; }

        public List<string> Requests { get; } = [];

        public List<string> Responses { get; } = [];

        public List<string> ReadRequests { get; } = [];

        public List<string> ReadResponses { get; } = [];

        public void Halt(ChannelPushStop stop, string message)
        {
            Stop = stop;
            Message = message;
        }

        public void Put(ChannelPushTarget target, ChannelCellState state, int? quantity = null, int? held = null, string? message = null)
            => Cells[(target.RoomTypeId, target.Night)] = new ChannelPushCell(target.RoomTypeId, target.Night, state, quantity, held, message);
    }

    private sealed record Sending(ChannelPushTarget Target, string RoomCode, int Quantity, int? Held);

    public async Task<ChannelPushReport> RunAsync(ChannelPushRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var watch = Stopwatch.StartNew();
        var run = new Run { Request = request, Lease = request.Lease, DecreaseOnly = request.OnlyDecrease, PulledAt = _clock.Now };
        var targets = request.Targets.Select(x => x with { Night = x.Night.Date }).GroupBy(x => (x.RoomTypeId, x.Night)).Select(g => g.Last()).ToList();
        var chunks = ChannelPushRules.Chunks(targets.Select(x => x.Night));
        for (var i = 0; i < chunks.Count && run.Stop == ChannelPushStop.None; i++)
        {
            if (request.Deadline is { } deadline && _clock.Now >= deadline)
            {
                run.Halt(ChannelPushStop.Timeout, ChannelPushRules.MsgTimeout);
                break;
            }

            if (request.PullAgain is { } pull && !run.DecreaseOnly && _clock.Now - run.PulledAt >= ChannelPushRules.PullAgainAfter)
            {
                if (await pull(ct))
                    run.PulledAt = _clock.Now;
                else
                    run.DecreaseOnly = true;
            }

            var (from, to) = chunks[i];
            await ChunkAsync(run, targets.Where(x => x.Night >= from && x.Night <= to).ToList(), from, to, ct);
            if (run.Stop != ChannelPushStop.None)
                break;
            if (await _states.RenewPushLeaseAsync(run.Lease, LeaseDuration, ct) is { } renewed)
            {
                run.Lease = renewed;
                request.LeaseRenewed?.Invoke(renewed);
            }
            else if (i < chunks.Count - 1)
                run.Halt(ChannelPushStop.LeaseLost, ChannelPushRules.MsgLeaseLost);
        }

        foreach (var target in targets.Where(x => !run.Cells.ContainsKey((x.RoomTypeId, x.Night))))
            run.Put(target, ChannelCellState.NotSent, message: run.Message);

        var cells = targets.Select(x => run.Cells[(x.RoomTypeId, x.Night)]).ToList();
        await LogAsync(run, cells, (int)watch.ElapsedMilliseconds, ct);
        return new ChannelPushReport(cells, run.Stop, run.Message, run.Lease) { DecreaseOnly = run.DecreaseOnly };
    }

    private async Task ChunkAsync(Run run, List<ChannelPushTarget> targets, DateTime from, DateTime to, CancellationToken ct)
    {
        if (!await GateAsync(run, ct))
            return;
        if (await _numbers.GetAsync(from, to, ct) is not { } mapping)
        {
            run.Halt(ChannelPushStop.SettingsChanged, ChannelPushRules.MsgChanged);
            return;
        }

        var codes = mapping.Rooms.ToDictionary(x => x.RoomTypeId, x => x.ChannelRoomCode);
        var wanted = targets.Where(x => codes.ContainsKey(x.RoomTypeId)).Select(x => codes[x.RoomTypeId]).Distinct(StringComparer.Ordinal).ToList();
        foreach (var target in targets.Where(x => !codes.ContainsKey(x.RoomTypeId)))
            run.Put(target, ChannelCellState.NotSent, message: MsgRoomChanged);
        if (wanted.Count == 0)
            return;

        var credential = Credential(run.Request.Settings);
        var read = await _inventory.ReadAsync(credential, wanted, from, to, ct);
        run.ReadRequests.AddRange(read.Requests);
        run.ReadResponses.AddRange(read.Responses);
        if (read.Failure is { } failure)
        {
            await FailAsync(run, failure.Error ?? HotelLinkErrorKind.KhongRo, failure.Message, failure.AccountRejected, ct);
            return;
        }

        // Số tính SAU lần đọc Hotel Link (có thể lâu vì giãn cách).
        if (await _numbers.GetAsync(from, to, ct) is not { } set)
        {
            run.Halt(ChannelPushStop.SettingsChanged, ChannelPushRules.MsgChanged);
            return;
        }

        var rooms = set.Rooms.ToDictionary(x => x.RoomTypeId, x => x.ChannelRoomCode);
        var numbers = set.Numbers.ToDictionary(x => (x.RoomTypeId, x.Night), x => x.Value);
        var pending = new List<Sending>();
        foreach (var target in targets.Where(x => codes.ContainsKey(x.RoomTypeId)))
        {
            var code = codes[target.RoomTypeId];
            if (read.Rejected.TryGetValue(code, out var refusal))
            {
                Reject(run, target, refusal);
                continue;
            }

            if (!rooms.TryGetValue(target.RoomTypeId, out var current) || current != code || !numbers.TryGetValue((target.RoomTypeId, target.Night), out var value))
            {
                run.Put(target, ChannelCellState.NotSent, message: MsgRoomChanged);
                continue;
            }

            var quantity = target.Manual ?? value;
            int? held = read.Values.TryGetValue((code, target.Night), out var known) ? known : null;
            if (held == quantity)
            {
                run.Put(target, ChannelCellState.Matched, quantity, held);
                continue;
            }

            // Chưa nhận được đơn: chỉ gửi khi CHẮC là giảm (số đang giữ đã biết và lớn hơn).
            if ((run.DecreaseOnly || run.Request.NoIncrease) && !ChannelPushRules.SafeWhenUnsure(held, quantity))
            {
                run.Put(target, ChannelCellState.NotSent, quantity, held, run.Request.NoIncrease ? ChannelPushRules.MsgNoIncrease : ChannelPushRules.MsgDecreaseOnly);
                continue;
            }

            run.Differing++;
            if (run.Request.Settings.Mode != EChannelMode.Live)
                run.Put(target, ChannelCellState.Tested, quantity, held, ChannelPushRules.MsgTestNotSent);
            else
                pending.Add(new Sending(target, code, quantity, held));
        }

        if (pending.Count > 0)
            await SendAsync(run, credential, pending, ct);
        if (run.Stop == ChannelPushStop.None)
            HaltIfAllRefused(run, targets.Where(x => codes.ContainsKey(x.RoomTypeId)).ToList());
    }

    /// <summary>Mọi loại (từ hai trở lên) bị từ chối CÙNG một câu ⇒ lỗi chung của kết nối, không phải của từng loại: coi là lỗi tạm và dừng lượt.</summary>
    private static void HaltIfAllRefused(Run run, List<ChannelPushTarget> targets)
    {
        if (targets.Select(x => x.RoomTypeId).Distinct().Count() < 2)
            return;
        var cells = targets.Select(x => run.Cells[(x.RoomTypeId, x.Night)]).ToList();
        if (cells.Any(x => x.State != ChannelCellState.Rejected) || cells.Select(x => x.Message).Distinct(StringComparer.Ordinal).Count() != 1)
            return;
        var message = cells[0].Message ?? ChannelPushRules.MsgRejected;
        run.RejectedMessage = null;
        run.Error = HotelLinkErrorKind.TamThoi;
        run.Halt(ChannelPushStop.Transient, message);
        foreach (var target in targets)
            run.Put(target, ChannelCellState.NotSent, message: message);
    }

    /// <summary>Gửi một lần cho mọi loại; bị từ chối thì gửi lại từng loại (số tuyệt đối nên gửi lại không sai).</summary>
    private async Task SendAsync(Run run, HotelLinkCredential credential, List<Sending> pending, CancellationToken ct)
    {
        var batches = new Queue<List<Sending>>();
        batches.Enqueue(pending);
        while (batches.TryDequeue(out var batch))
        {
            if (!await GateAsync(run, ct))
                return;
            foreach (var item in batch)
                run.Request.Sending?.Invoke(item.Target.RoomTypeId, item.Target.Night, item.Quantity);
            var result = await _link.SaveInventoryAsync(credential, ChannelPushRules.Merge(batch.Select(x => (x.RoomCode, x.Target.Night, x.Quantity))), ct);
            if (result.RequestPayload is { } request)
                run.Requests.Add(request);
            if (result.ResponsePayload is { } response)
                run.Responses.Add(response);
            if (result.Ok)
            {
                foreach (var item in batch)
                    run.Put(item.Target, ChannelCellState.Pushed, item.Quantity, item.Held);
                continue;
            }

            if (!result.Refused || result.Error == HotelLinkErrorKind.XacThuc)
            {
                await FailAsync(run, result.Error!.Value, result.Message, result.AccountRejected, ct);
                return;
            }

            var byRoom = batch.GroupBy(x => x.RoomCode, StringComparer.Ordinal).Select(g => g.ToList()).ToList();
            if (byRoom.Count > 1)
                byRoom.ForEach(batches.Enqueue);
            else
                foreach (var item in batch)
                    Reject(run, item.Target, result.Message, item.Quantity, item.Held);
        }
    }

    private static void Reject(Run run, ChannelPushTarget target, string? message, int? quantity = null, int? held = null)
    {
        run.RejectedMessage ??= message ?? ChannelPushRules.MsgRejected;
        run.Put(target, ChannelCellState.Rejected, quantity, held, message ?? ChannelPushRules.MsgRejected);
    }

    private async Task<bool> GateAsync(Run run, CancellationToken ct)
    {
        var current = await _settings.ReadAsync(ct);
        if (current is null || !current.Active || !run.Request.Settings.SameConnection(current) || (run.Request.Automatic && !current.PushEnabled))
        {
            run.Halt(ChannelPushStop.SettingsChanged, ChannelPushRules.MsgChanged);
            return false;
        }

        if ((await _states.GetAsync(ct))?.PushLeaseUntil != run.Lease)
        {
            run.Halt(ChannelPushStop.LeaseLost, ChannelPushRules.MsgLeaseLost);
            return false;
        }

        return true;
    }

    private async Task FailAsync(Run run, HotelLinkErrorKind error, string? message, bool accountRejected, CancellationToken ct)
    {
        run.Error = error;
        if (error != HotelLinkErrorKind.XacThuc)
        {
            run.Halt(ChannelPushStop.Transient, error == HotelLinkErrorKind.TamThoi ? ChannelPushRules.MsgNoAnswer : message ?? ChannelPushRules.MsgNoAnswer);
            return;
        }

        run.Halt(ChannelPushStop.Auth, message ?? ChannelPushRules.MsgKeyRejected);
        // Đọc lại mã và khoá sau lời gọi: khoá vừa đổi thì lời từ chối của khoá cũ không nói gì về khoá mới.
        if (!accountRejected && await _settings.ReadAsync(ct) is { } current && run.Request.Settings.SameConnection(current))
            await _states.SetAuthAsync(false, ct);
    }

    private async Task LogAsync(Run run, List<ChannelPushCell> cells, int durationMs, CancellationToken ct)
    {
        var pushed = cells.Count(x => x.State == ChannelCellState.Pushed);
        var test = run.Request.Settings.Mode != EChannelMode.Live;
        var failed = run.RejectedMessage is not null || run.Error is not null;
        if (pushed == 0 && !failed && !(test && run.Differing > 0))
            return;

        var errorCode = run.Error?.Code() ?? (run.RejectedMessage is null ? null : HotelLinkErrorKind.VinhVien.Code());
        var message = run.Error is not null ? run.Message : run.RejectedMessage ?? (test ? ChannelPushRules.MsgTestNotSent : null);
        var sent = run.Requests.Count > 0;
        await _syncLog.WriteAsync(new ChannelSyncLogEntry
        {
            Operation = EChannelSyncOp.Push,
            Result = failed ? EChannelSyncResult.Failed : test ? EChannelSyncResult.Test : EChannelSyncResult.Success,
            Scope = ChannelPushRules.Scope(cells.Select(x => (x.RoomTypeId, x.Night)).ToList()),
            ItemCount = test ? run.Differing : pushed,
            ErrorCode = errorCode,
            Message = message,
            RequestPayload = ChannelPushRules.Payload(sent ? run.Requests : run.ReadRequests),
            ResponsePayload = ChannelPushRules.Payload(sent ? run.Responses : run.ReadResponses),
            DurationMs = durationMs,
            Automatic = run.Request.Automatic,
        }, ct);
    }

    private static HotelLinkCredential Credential(ChannelLinkSettings settings) => new(settings.HotelId, settings.PropertyCode!, settings.AuthKey!);
}

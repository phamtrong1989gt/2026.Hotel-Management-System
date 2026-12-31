using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelSyncService"/>. Số phòng lấy ở <see cref="IChannelRoomNumbers"/>, gửi qua <see cref="IChannelPushRunner"/> — cùng hai hàm của job.
/// Không lệnh nào giữ giao dịch CSDL trong lúc gọi Hotel Link.
/// </summary>
public sealed partial class ChannelSyncService : IChannelSyncService
{
    public const int MaxDays = 31;
    public const int MaxPushCells = 2000;

    public const string NotReadyOff = "OFF";
    public const string NotReadyNoMap = "NO_MAP";
    public const string NotReadyNoDate = "NO_SYSTEM_DATE";

    public const string FieldNotReady = "NOT_READY";
    public const string MsgOff = "Hotel Link đang tắt";
    public const string MsgNotConfigured = "Chưa cấu hình kết nối";
    public const string MsgNoMap = "Chưa ghép loại phòng nào với Hotel Link";
    public const string MsgNoDate = "Khách sạn chưa có ngày hệ thống";
    public const string MsgPastDate = "Không chọn ngày đã qua";
    public const string MsgTooFar = "Ngày vượt quá khoảng đồng bộ";
    public const string MsgDays = "Chỉ xem tối đa 31 ngày một lần";
    public const string MsgNoCells = "Chưa có ô nào để đẩy";
    public const string MsgTooManyCells = "Đẩy tối đa 2000 ô một lần";
    public const string MsgBadCell = "Danh sách ô chưa đủ loại phòng, ngày, số";
    public const string MsgDuplicateCell = "Một ô được gửi hai lần";
    public const string MsgNotMapped = "Loại phòng chưa ghép với Hotel Link";
    public const string MsgQuantity = "Số phòng phải từ 0 đến quỹ phòng của loại";
    public const string MsgInactive = "Loại phòng đã ngừng dùng, chỉ đẩy được số 0";

    private const string ActionRead = "read-channel";

    private static readonly TimeSpan LeaseWait = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan LeaseRetry = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan PullStaleAfter = TimeSpan.FromMinutes(10);

    private readonly ILogger<ChannelSyncService> _logger;
    private readonly IChannelRoomNumbers _numbers;
    private readonly IChannelLinkSettingsReader _settings;
    private readonly IChannelConnectionStateStore _states;
    private readonly IChannelInventoryReader _inventory;
    private readonly IChannelPushRunner _push;
    private readonly IChannelChangeRepository _changes;
    private readonly IChannelSyncLogRepository _logs;
    private readonly ITimeSystemView _timeSystem;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuthorizedUserResolver _authorizedUsers;
    private readonly IHotelLinkClock _clock;
    private readonly IClock _today;
    private readonly ChannelActionThrottle _throttle;

    public ChannelSyncService(ILogger<ChannelSyncService> logger, IChannelRoomNumbers numbers, IChannelLinkSettingsReader settings, IChannelConnectionStateStore states,
        IChannelInventoryReader inventory, IChannelPushRunner push, IChannelChangeRepository changes, IChannelSyncLogRepository logs, ITimeSystemView timeSystem,
        IUserRepository users, ICurrentUserService currentUser, IAuthorizedUserResolver authorizedUsers, IHotelLinkClock clock, IClock today,
        ChannelActionThrottle throttle)
    {
        _logger = logger;
        _numbers = numbers;
        _settings = settings;
        _states = states;
        _inventory = inventory;
        _push = push;
        _changes = changes;
        _logs = logs;
        _timeSystem = timeSystem;
        _users = users;
        _currentUser = currentUser;
        _authorizedUsers = authorizedUsers;
        _clock = clock;
        _today = today;
        _throttle = throttle;
    }

    public async Task<APIResponse<ChannelSyncBoardDTO>> Board(ChannelSyncRangeCommand model, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(model);
            var data = new ChannelSyncBoardDTO();
            var settings = await _settings.ReadAsync(ct);
            data.Mode = settings?.Mode ?? EChannelMode.Test;
            if (settings is null || !settings.Active)
            {
                data.NotReady = NotReadyOff;
                return APIResponseWith<ChannelSyncBoardDTO>.StatusOk(data);
            }

            if (await _timeSystem.GetAsync(ct) is not { } system)
            {
                data.NotReady = NotReadyNoDate;
                return APIResponseWith<ChannelSyncBoardDTO>.StatusOk(data);
            }

            var start = ChannelPushRules.PushStart(system.Date, _today.Now);
            var (from, to, error) = Range(model, system.Date.Date, start);
            if (error is not null)
                return Reject<ChannelSyncBoardDTO>(error.Value.Message, error.Value.Field);
            data.PushUntil = ChannelPushRules.PushUntil(start, settings.PushDays);
            var set = (await _numbers.GetAsync(from, to, ct))!;
            (data.SystemDate, data.From, data.To, data.Unmapped) = (set.SystemDate, from, to, [.. set.Unmapped]);
            data.Status = await StatusAsync(settings, ct);
            if (set.Rooms.Count == 0)
            {
                data.NotReady = NotReadyNoMap;
                return APIResponseWith<ChannelSyncBoardDTO>.StatusOk(data);
            }

            var numbers = set.Numbers.ToLookup(x => x.RoomTypeId);
            data.Rooms = Selected(set.Rooms, model.RoomTypeIds).Select(room => new ChannelSyncRoomDTO
            {
                RoomTypeId = room.RoomTypeId, RoomTypeName = room.Name, ChannelName = room.ChannelRoomName, Total = room.Total, Reserve = room.Reserve, Inactive = room.Inactive,
                Cells = numbers[room.RoomTypeId].Select(x => new ChannelSyncCellDTO { Date = x.Night, Free = x.Free, Base = x.Value, Blocked = x.Blocked, Held = x.Held, ChannelHold = x.ChannelHold }).ToList(),
            }).ToList();
            return APIResponseWith<ChannelSyncBoardDTO>.StatusOk(data);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelSyncBoardDTO>(ex); }
    }

    public async Task<APIResponse<ChannelSyncReadDTO>> ReadChannel(ChannelSyncRangeCommand model, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(model);
            var (settings, refusal) = await ReadyAsync(ct);
            if (refusal is not null)
                return Reject<ChannelSyncReadDTO>(refusal.Value.Message, refusal.Value.Field);
            var system = (await _timeSystem.GetAsync(ct))!.Date.Date;
            var (from, to, error) = Range(model, system, ChannelPushRules.PushStart(system, _today.Now));
            if (error is not null)
                return Reject<ChannelSyncReadDTO>(error.Value.Message, error.Value.Field);
            // Chỉ cần ghép loại phòng ⇒ tính một đêm.
            var rooms = Selected((await _numbers.GetAsync(from, from, ct))!.Rooms, model.RoomTypeIds).ToList();
            if (rooms.Count == 0)
                return Reject<ChannelSyncReadDTO>(MsgNoMap, FieldNotReady);

            if (!_throttle.TryEnter(settings!.HotelId, ActionRead))
                return Reject<ChannelSyncReadDTO>(ChannelPushRules.MsgReadTooSoon);

            var credential = new HotelLinkCredential(settings!.HotelId, settings.PropertyCode!, settings.AuthKey!);
            var codes = rooms.Select(x => x.ChannelRoomCode).ToList();
            var nights = Enumerable.Range(0, (to - from).Days + 1).Select(i => from.AddDays(i));
            var data = new ChannelSyncReadDTO { ReadAt = AppClock.Now };
            string? message = null;
            HotelLinkResult<HotelLinkInventoryList>? failure = null;
            var chunksRead = 0;
            foreach (var (start, end) in ChannelPushRules.Chunks(nights))
            {
                var read = await _inventory.ReadAsync(credential, codes, start, end, ct);
                if (read.Failure is { } failed)
                {
                    failure = failed;
                    message = failed.Error == HotelLinkErrorKind.TamThoi ? ChannelPushRules.MsgNoAnswer : failed.Message ?? ChannelPushRules.MsgNoAnswer;
                    break;
                }

                chunksRead++;
                foreach (var room in rooms)
                {
                    read.Rejected.TryGetValue(room.ChannelRoomCode, out var rejected);
                    message ??= rejected is null ? null : ChannelPushRules.MsgRejected;
                    for (var night = start; night <= end; night = night.AddDays(1))
                        data.Cells.Add(new ChannelSyncHeldDTO
                        {
                            RoomTypeId = room.RoomTypeId, Date = night, Error = rejected,
                            Channel = read.Values.TryGetValue((room.ChannelRoomCode, night), out var value) ? value : null,
                        });
                }
            }

            // Cấu hình đổi trong lúc đọc: số vừa đọc là của kết nối cũ, không ghi gì và không trả.
            if (await _settings.ReadAsync(ct) is not { } current || !settings.SameConnection(current))
                return Reject<ChannelSyncReadDTO>(ChannelPushRules.MsgChanged);
            if (failure is { Error: HotelLinkErrorKind.XacThuc, AccountRejected: false })
                await _states.SetAuthAsync(false, ct);
            if (chunksRead == 0 && message is not null)
                return Reject<ChannelSyncReadDTO>(message);
            data.Warning = message;
            return APIResponseWith<ChannelSyncReadDTO>.StatusOk(data, message);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelSyncReadDTO>(ex); }
    }

    public async Task<APIResponse<ChannelSyncHoldsDTO>> Holds(ChannelSyncHoldsCommand model, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(model);
            if (model.RoomTypeId is not { } roomTypeId || model.Date is not { } date)
                return Reject<ChannelSyncHoldsDTO>(MsgBadCell);
            if (await _numbers.GetHoldsAsync(roomTypeId, date.Date, ct) is not { } holds)
                return Reject<ChannelSyncHoldsDTO>(MsgNotMapped, "RoomTypeId");

            var seeGuests = Can("Reservation", "Index");
            var number = holds.Number;
            return APIResponseWith<ChannelSyncHoldsDTO>.StatusOk(new ChannelSyncHoldsDTO
            {
                Total = number.Total, Blocked = number.Blocked, Held = number.Held, ChannelHold = number.ChannelHold, Free = number.Free, Reserve = number.Reserve, Base = number.Value,
                Rows = holds.Lines.Select((x, i) => new ChannelSyncHoldDTO
                {
                    Id = i + 1, Room = x.Room ?? string.Empty, Code = x.Code, Guest = x.Kind == ChannelHoldKind.Blocked || seeGuests ? x.Guest : null, From = x.From, To = x.To,
                    Status = x.Kind switch { ChannelHoldKind.InHouse => (int)EReservationRoomStatus.Checkin, ChannelHoldKind.Blocked => 99, _ => (int)EReservationRoomStatus.Booked },
                    ChannelOrder = x.Kind == ChannelHoldKind.ChannelOrder,
                }).ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelSyncHoldsDTO>(ex); }
    }

    public async Task<APIResponse<ChannelSyncPushDTO>> Push(ChannelSyncPushCommand model, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(model);
            var cells = model.Cells;
            if (cells is null || cells.Count == 0)
                return Reject<ChannelSyncPushDTO>(MsgNoCells, "Cells");
            if (cells.Count > MaxPushCells)
                return Reject<ChannelSyncPushDTO>(MsgTooManyCells, "Cells");
            if (cells.Any(x => x is null || x.RoomTypeId is null || x.Date is null || x.Quantity is null))
                return Reject<ChannelSyncPushDTO>(MsgBadCell, "Cells");
            var targets = cells.Select(x => new ChannelPushTarget(x.RoomTypeId!.Value, x.Date!.Value.Date, x.Quantity!.Value)).ToList();
            if (targets.Select(x => (x.RoomTypeId, x.Night)).Distinct().Count() != targets.Count)
                return Reject<ChannelSyncPushDTO>(MsgDuplicateCell, "Cells");

            var (settings, refusal) = await ReadyAsync(ct);
            if (refusal is not null)
                return Reject<ChannelSyncPushDTO>(refusal.Value.Message, refusal.Value.Field);
            var system = (await _timeSystem.GetAsync(ct))!.Date.Date;
            var (first, last) = (targets.Min(x => x.Night), targets.Max(x => x.Night));
            var start = ChannelPushRules.PushStart(system, _today.Now);
            if (first < start)
                return Reject<ChannelSyncPushDTO>(MsgPastDate, "Cells");
            var until = ChannelPushRules.PushUntil(start, settings!.PushDays);
            if (last > until)
                return Reject<ChannelSyncPushDTO>(string.Format(CultureInfo.InvariantCulture, ChannelPushRules.MsgPushLimit, until), "Cells");

            var rooms = (await _numbers.GetAsync(first, first, ct))!.Rooms.ToDictionary(x => x.RoomTypeId);
            foreach (var target in targets)
            {
                if (!rooms.TryGetValue(target.RoomTypeId, out var room))
                    return Reject<ChannelSyncPushDTO>(MsgNotMapped, "Cells");
                if (target.Manual < 0 || target.Manual > room.Total)
                    return Reject<ChannelSyncPushDTO>(MsgQuantity, "Cells");
                if (room.Inactive && target.Manual != 0)
                    return Reject<ChannelSyncPushDTO>(MsgInactive, "Cells");
            }

            var lease = await AcquireAsync(ct);
            if (lease is null)
                return Reject<ChannelSyncPushDTO>(ChannelPushRules.MsgBusy);
            var held = lease.Value;
            var sending = new List<ChannelPushTarget>();
            ChannelPushReport report;
            // Đã giành lượt thì chạy tới cùng: người dùng đóng trang không được để lại số đã gửi mà không ghi nhật ký, không xếp trả lại (vẫn có hạn 8 phút).
            try
            {
                var pulled = await _states.GetAsync(CancellationToken.None);
                var noIncrease = settings.Mode == EChannelMode.Live && (pulled?.FirstLivePullDone != true || ChannelPushRules.SwitchedSince(settings.SwitchedAt, pulled.LastPullAt));
                report = await _push.RunAsync(new ChannelPushRequest
                {
                    Targets = targets, Settings = settings, Lease = held, Deadline = _clock.Now + ChannelAutoPush.RunLimit, LeaseRenewed = x => held = x,
                    NoIncrease = noIncrease, Sending = (type, night, quantity) => sending.Add(new ChannelPushTarget(type, night, quantity)),
                }, CancellationToken.None);
                held = report.Lease;
                // Loại vừa đẩy tay được ⇒ dòng Lỗi của loại đó đáng thử lại ngay.
                var accepted = report.Cells.Where(x => x.State is ChannelCellState.Pushed or ChannelCellState.Matched).Select(x => x.RoomTypeId).Distinct().ToList();
                if (accepted.Count > 0)
                    await ChannelFailedRows.RequeueAsync(_changes, accepted, userAction: true, CancellationToken.None);
            }
            finally
            {
                try
                {
                    await RestoreLaterAsync(sending, CancellationToken.None);
                }
                finally
                {
                    await _states.ReleasePushLeaseAsync(held, CancellationToken.None);
                }
            }

            return Result(report, targets, settings.Mode);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelSyncPushDTO>(ex); }
    }

    private static APIResponse<ChannelSyncPushDTO> Result(ChannelPushReport report, List<ChannelPushTarget> targets, EChannelMode mode)
    {
        var sent = targets.ToDictionary(x => (x.RoomTypeId, x.Night), x => x.Manual);
        var data = new ChannelSyncPushDTO
        {
            Test = mode != EChannelMode.Live,
            Pushed = report.Count(ChannelCellState.Pushed),
            Matched = report.Count(ChannelCellState.Matched),
            Rejected = report.Count(ChannelCellState.Rejected),
            NotSent = report.Count(ChannelCellState.NotSent),
            Tested = report.Count(ChannelCellState.Tested),
            Warning = report.Count(ChannelCellState.Rejected) > 0 ? ChannelPushRules.MsgRejected : report.Message,
            Cells = report.Cells.Select(x => new ChannelSyncPushCellDTO
            {
                RoomTypeId = x.RoomTypeId, Date = x.Night, Message = x.Message,
                State = x.State switch { ChannelCellState.Pushed => "pushed", ChannelCellState.Matched => "matched", ChannelCellState.Rejected => "rejected", ChannelCellState.Tested => "tested", _ => "notSent" },
                Channel = x.State is ChannelCellState.Pushed or ChannelCellState.Matched ? sent[(x.RoomTypeId, x.Night)] : x.Held,
            }).ToList(),
        };
        // Không ô nào xử lý được vì lượt đứt ⇒ báo lỗi; một phần thì trả kết quả từng ô kèm câu.
        if (report.Stop != ChannelPushStop.None && data.NotSent == data.Cells.Count)
            return Reject<ChannelSyncPushDTO>(report.Message ?? ChannelPushRules.MsgNoAnswer);
        return APIResponseWith<ChannelSyncPushDTO>.StatusOk(data, data.Warning);
    }

    /// <summary>
    /// Số sửa tay chỉ tạm (R-16-05-5): MỌI ô đã thử gửi (kể cả không rõ kết quả) mà khác số PMS thì xếp hàng đợi để lượt tự động sau đưa về.
    /// Chạy thử không gửi nên không có ô nào.
    /// </summary>
    private async Task RestoreLaterAsync(List<ChannelPushTarget> sending, CancellationToken ct)
    {
        if (sending.Count == 0 || await _numbers.GetAsync(sending.Min(x => x.Night), sending.Max(x => x.Night), ct) is not { } set)
            return;
        var numbers = set.Numbers.ToDictionary(x => (x.RoomTypeId, x.Night), x => x.Value);
        var manual = sending.Where(x => !numbers.TryGetValue((x.RoomTypeId, x.Night), out var value) || value != x.Manual).ToList();
        if (manual.Count == 0)
            return;

        var now = AppClock.Now;   // [giờ-thật] mốc xếp hàng
        var hotelId = (await _settings.ReadAsync(ct))!.HotelId;
        var rows = manual.GroupBy(x => x.RoomTypeId).Select(g => new ChannelChange
        {
            HotelId = hotelId, RoomTypeId = g.Key, DateFrom = DateOnly.FromDateTime(g.Min(x => x.Night)), DateTo = DateOnly.FromDateTime(g.Max(x => x.Night)),
            SourceEventCode = ChannelPushRules.SourceManual, Status = EChannelChangeStatus.Pending, NextAttemptAt = now, CreatedDate = now,
        }).ToList();
        await _changes.AddRangeAsync(rows, ct);
        await _changes.SaveChangesAsync(ct);
    }

    /// <summary>Đang có lượt khác thì chờ tối đa 20 giây (R-16-05-7).</summary>
    private async Task<DateTime?> AcquireAsync(CancellationToken ct)
    {
        var until = _clock.Now + LeaseWait;
        while (true)
        {
            if (await _states.TryAcquirePushLeaseAsync(ChannelPushRunner.LeaseDuration, ct) is { } lease)
                return lease;
            if (_clock.Now >= until)
                return null;
            await _clock.DelayAsync(LeaseRetry, ct);
        }
    }

    /// <summary>Đủ điều kiện gọi Hotel Link: đang bật, đã cấu hình, khoá chưa bị từ chối, có ngày hệ thống.</summary>
    private async Task<(ChannelLinkSettings? Settings, (string Message, string? Field)? Refusal)> ReadyAsync(CancellationToken ct)
    {
        var settings = await _settings.ReadAsync(ct);
        if (settings is null || !settings.Active)
            return (null, (MsgOff, FieldNotReady));
        if (!settings.Configured || await _states.GetAsync(ct) is not { } state)
            return (null, (MsgNotConfigured, FieldNotReady));
        if (state.LastAuthOk == false)
            return (null, (ChannelPushRules.MsgKeyRejected, FieldNotReady));
        return await _timeSystem.GetAsync(ct) is null ? (null, (MsgNoDate, FieldNotReady)) : (settings, null);
    }

    private static (DateTime From, DateTime To, (string Message, string Field)? Error) Range(ChannelSyncRangeCommand model, DateTime system, DateTime start)
    {
        var from = model.From?.Date ?? start;
        var days = model.Days ?? MaxDays;
        if (days < 1 || days > MaxDays)
            return (from, from, (MsgDays, "Days"));
        if (from < system)
            return (from, from, (MsgPastDate, "From"));
        if (from >= system.AddDays(ChannelChangeRules.WindowDays))
            return (from, from, (MsgTooFar, "From"));
        if (from < start)
            from = start;
        return (from, from.AddDays(days - 1), null);
    }

    private static IEnumerable<ChannelRoomInfo> Selected(IEnumerable<ChannelRoomInfo> rooms, List<int>? ids)
        => ids is { Count: > 0 } ? rooms.Where(x => ids.Contains(x.RoomTypeId)) : rooms;

    private async Task<ChannelSyncStatusDTO> StatusAsync(ChannelLinkSettings settings, CancellationToken ct)
    {
        var state = await _states.GetAsync(ct);
        var now = AppClock.Now;   // [giờ-thật] «cách đây bao lâu» của job
        var data = new ChannelSyncStatusDTO
        {
            AuthOk = state?.LastAuthOk, PushEnabled = settings.PushEnabled, PushIntervalMinutes = settings.PushIntervalMinutes,
            AutoAt = state?.LastPushAt, AutoOk = state?.LastPushOk, AutoCells = state?.LastPushCells ?? 0, AutoMessage = state?.LastPushMessage,
            AutoOverdue = settings.PushEnabled && settings.Mode == EChannelMode.Live && state?.LastPushAt is { } last
                && now - last > TimeSpan.FromMinutes(3 * Math.Max(1, settings.PushIntervalMinutes)),
            PullAt = state?.LastPullAt, PullOk = state?.LastPullOk, PullOrders = state?.LastPullOrders ?? 0,
            PullStale = state?.LastPullOk != true || state.LastPullAt is not { } pull || now - pull > PullStaleAfter,
        };
        var manual = (await _logs.SearchTopAsync(1, x => x.Operation == EChannelSyncOp.Push && x.CreatedUser != 0, q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id),
            x => new ChannelSyncLog { Id = x.Id, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, ItemCount = x.ItemCount, Result = x.Result }, ct)).FirstOrDefault();
        if (manual is not null)
        {
            var names = await UserNamesAsync([manual.CreatedUser], ct);
            data.Manual = new ChannelSyncManualRunDTO { At = manual.CreatedDate, User = names.GetValueOrDefault(manual.CreatedUser, string.Empty), Cells = manual.ItemCount, Result = manual.Result };
        }

        return data;
    }

    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var wanted = userIds.Where(x => x > 0).Distinct().ToList();
        var names = new Dictionary<int, string> { [0] = "Tự động" };
        if (wanted.Count == 0)
            return names;
        foreach (var user in await _users.GetAllAsync(x => wanted.Contains(x.Id), ct))
            names[user.Id] = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName ?? user.Id.ToString(CultureInfo.InvariantCulture) : user.DisplayName;
        return names;
    }

    private bool Can(string controller, string action)
    {
        var role = (_currentUser.RoleCode ?? string.Empty).Trim();
        var departmentId = _currentUser.DepartmentId;
        if (role.Length == 0 || departmentId <= 0)
            return false;
        var hashes = _authorizedUsers.GetRoleActionHashes(_currentUser.UserId, role, departmentId);
        return hashes is not null && new WorkItemContext(_currentUser.UserId, role, departmentId, hashes).Can(controller, action);
    }

    private static APIResponse<T> Reject<T>(string message, string? field = null) => APIResponseWith<T>.WithMessage(false, message, field);
}

using System.Data;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelConfigService"/> (F-16-01, F-16-02). Mỗi thẻ một lệnh, chỉ ghi cột của thẻ đó; nhật ký thao tác một dòng mỗi trường đổi (A-67).
/// <para>[Rule] Khoá xác thực không trả ra, không vào nhật ký; đường đọc và đường ghi cấu hình đều KHÔNG giải mã khoá — chỉ hai lệnh gọi Hotel Link đọc nó.</para>
/// <para>[Rule] Mọi điều kiện kiểm TRƯỚC lần ghi đầu của giao dịch; bị từ chối thì không ghi gì.</para>
/// </summary>
public sealed class ChannelConfigService : IChannelConfigService
{
    private static readonly JsonSerializerOptions CatalogJson = new(JsonSerializerDefaults.Web);

    private readonly IChannelConnectionRepository _connections;
    private readonly IChannelConnectionStateRepository _states;
    private readonly IChannelRoomMapRepository _maps;
    private readonly IChannelChangeRepository _changes;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IRoomRepository _rooms;
    private readonly IZoneRepository _zones;
    private readonly IBookingStatusRepository _bookingStatuses;
    private readonly IPartnerRepository _partners;
    private readonly IPaymentRepository _payments;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IHotelChannelSwitch _switch;
    private readonly IChannelConnectionStateStore _stateStore;
    private readonly IChannelSyncLogWriter _syncLog;
    private readonly IChannelOrderRequeue _requeue;
    private readonly IHotelLinkClient _link;
    private readonly ChannelActionThrottle _throttle;
    private readonly HotelLinkOptions _options;
    private readonly ChannelConnectionOptions _channel;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuthorizedUserResolver _users;
    private readonly ILogService _logService;
    private readonly ITransactionExecutor _transaction;
    private readonly ILogger<ChannelConfigService> _logger;

    public ChannelConfigService(
        ILogger<ChannelConfigService> logger,
        IChannelConnectionRepository connections,
        IChannelConnectionStateRepository states,
        IChannelRoomMapRepository maps,
        IChannelChangeRepository changes,
        IRoomTypeRepository roomTypes,
        IRoomRepository rooms,
        IZoneRepository zones,
        IBookingStatusRepository bookingStatuses,
        IPartnerRepository partners,
        IPaymentRepository payments,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        IHotelChannelSwitch channelSwitch,
        IChannelConnectionStateStore stateStore,
        IChannelSyncLogWriter syncLog,
        IChannelOrderRequeue requeue,
        IHotelLinkClient link,
        ChannelActionThrottle throttle,
        IOptions<HotelLinkOptions> options,
        IOptions<ChannelConnectionOptions> channel,
        ICurrentUserService currentUser,
        IAuthorizedUserResolver users,
        ILogService logService,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _connections = connections;
        _states = states;
        _maps = maps;
        _changes = changes;
        _roomTypes = roomTypes;
        _rooms = rooms;
        _zones = zones;
        _bookingStatuses = bookingStatuses;
        _partners = partners;
        _payments = payments;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _switch = channelSwitch;
        _stateStore = stateStore;
        _syncLog = syncLog;
        _requeue = requeue;
        _link = link;
        _throttle = throttle;
        _options = options.Value;
        _channel = channel.Value;
        _currentUser = currentUser;
        _users = users;
        _logService = logService;
        _transaction = transaction;
    }

    // ── ĐỌC ──────────────────────────────────────────────

    public async Task<APIResponse<ChannelConnectionDTO>> GetAsync(string requestBaseUrl, CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
            if (hotel is null)
                return APIResponseWith<ChannelConnectionDTO>.WithMessage(false, ResponseMessages.NotFound);

            var row = await _connections.GetRowAsync(ct);
            var state = await _stateStore.GetAsync(ct);
            var defaults = new ChannelConnection();   // khách sạn chưa lưu lần nào: trả mặc định, không ghi (luồng chính 1)
            var catalog = Catalog(state);
            var canEdit = CanEdit();
            var dto = new ChannelConnectionDTO
            {
                Active = hotel.ChannelSyncEnabled == true,
                Available = _channel.Available,
                UpdatedDate = row is null ? null : CatalogEditStamp.Of(row.UpdatedDate, row.CreatedDate),
                PropertyCode = row?.PropertyCode,
                HasAuthKey = row?.HasAuthKey == true,
                AuthKeyUnreadable = row?.HasAuthKey == true && await ReadKeyAsync(ct) is null,
                Mode = row?.Mode ?? defaults.Mode,
                LastAuthAt = state?.LastAuthAt,
                LastAuthOk = state?.LastAuthOk,
                PushEnabled = row?.PushEnabled ?? defaults.PushEnabled,
                PushIntervalMinutes = row?.PushIntervalMinutes ?? defaults.PushIntervalMinutes,
                PushDays = row?.PushDays ?? defaults.PushDays,
                PullEnabled = row?.PullEnabled ?? defaults.PullEnabled,
                PullIntervalMinutes = row?.PullIntervalMinutes ?? defaults.PullIntervalMinutes,
                PullLookbackDays = row?.PullLookbackDays ?? defaults.PullLookbackDays,
                LastPushAt = state?.LastPushAt,
                LastPushOk = state?.LastPushOk,
                LastPushCells = state?.LastPushCells,
                LastPushMessage = state?.LastPushMessage,
                LastPullAt = state?.LastPullAt,
                LastPullOk = state?.LastPullOk,
                LastPullOrders = state?.LastPullOrders,
                LastPullMessage = state?.LastPullMessage,
                LastOrderAt = state?.LastOrderAt,
                WebhookUrl = canEdit && row is not null ? WebhookUrl(row.WebhookKey, requestBaseUrl) : null,
                WebhookHidden = !canEdit,
                BookingStatusId = row?.BookingStatusId,
                PartnerId = row?.PartnerId,
                PaymentId = row?.PaymentId,
                RoomCatalogAt = state?.RoomCatalogAt,
                ChannelRooms = catalog,
                RoomTypes = await RoomRowsAsync(ct),
            };
            dto.Band = ChannelConfigRules.Band(dto.Active, !string.IsNullOrEmpty(dto.PropertyCode) && dto.HasAuthKey, dto.LastAuthOk, dto.Mode, dto.PushEnabled);

            var bookingStatusId = row?.BookingStatusId;
            var partnerId = row?.PartnerId;
            var paymentId = row?.PaymentId;
            dto.BookingStatuses = (await _bookingStatuses.GetAllAsync(x => x.Status || x.Id == bookingStatusId, ct))
                .OrderBy(x => x.Name).Select(x => new ChannelOptionDTO { Id = x.Id, Name = x.Name }).ToList();
            dto.Partners = (await _partners.GetAllAsync(x => x.Status || x.Id == partnerId, ct))
                .OrderBy(x => x.Name).Select(x => new ChannelOptionDTO { Id = x.Id, Name = x.Name }).ToList();
            dto.Payments = (await _payments.GetAllAsync(x => x.Status || x.Id == paymentId, ct))
                .OrderBy(x => x.Name).Select(x => new ChannelOptionDTO { Id = x.Id, Name = x.Name }).ToList();
            return APIResponseWith<ChannelConnectionDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelConnectionDTO>(ex); }
    }

    // ── CÔNG TẮC ─────────────────────────────────────────

    public async Task<APIResponse<bool>> SetActive(SetChannelActiveCommand model, CancellationToken ct = default)
    {
        try
        {
            if (model.Active is not { } active)
                return Reject("Giá trị bật / tắt không được để trống", nameof(SetChannelActiveCommand.Active));

            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var reason = $"{(active ? "Bật" : "Tắt")} ở màn Cấu hình Hotel Link";
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var result = await _switch.SetAsync(hotelId, active, reason, ct);
                if (!result.Status)
                    return Reject(result.Message, result.Field is null ? null : nameof(SetChannelActiveCommand.Active));
                if (active)
                    await EnsureRowsAsync(ct);
                return Done();
            }, cancellationToken: ct);
        }
        catch (DbUpdateConcurrencyException) { return CatalogEditStamp.StateChanged<bool>(); }
        catch (Exception ex) when (IsConflict(ex)) { return Reject(ChannelConfigRules.MsgConflict); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    // ── KẾT NỐI ──────────────────────────────────────────

    public async Task<APIResponse<bool>> SaveConnection(SaveChannelConnectionCommand model, CancellationToken ct = default)
    {
        try
        {
            var code = model.PropertyCode?.Trim() ?? string.Empty;
            var key = model.AuthKey?.Trim() ?? string.Empty;
            if (code.Length == 0)
                return Reject(ChannelConfigRules.MsgPropertyCodeRequired, nameof(model.PropertyCode));
            if (code.Length > ChannelConnection.PropertyCodeMaxLength)
                return Reject("Mã trên Hotel Link tối đa 100 ký tự", nameof(model.PropertyCode));
            if (key.Length > ChannelConnection.AuthKeyMaxLength)
                return Reject("Khoá xác thực tối đa 200 ký tự", nameof(model.AuthKey));
            if (model.Mode is not { } mode || !Enum.IsDefined(mode))
                return Reject("Chọn chế độ", nameof(model.Mode));

            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var row = await _connections.GetRowAsync(ct);
                if (IsStale(row, model.ExpectedUpdatedDate))
                    return CatalogEditStamp.StateChanged<bool>();
                if (key.Length == 0 && row?.HasAuthKey != true)
                    return Reject(ChannelConfigRules.MsgAuthKeyRequired, nameof(model.AuthKey));

                var oldCode = row?.PropertyCode;
                var oldMode = row?.Mode ?? EChannelMode.Test;
                var codeChanged = !string.Equals(oldCode, code, StringComparison.Ordinal);
                var keyChanged = key.Length > 0;
                var mappings = (await _maps.GetAllAsync(x => x.Id > 0, ct)).ToList();
                if (codeChanged && oldCode is not null && mappings.Count > 0)
                    return Reject(ChannelConfigRules.MsgHasRoomMap, nameof(model.PropertyCode));

                var goingLive = oldMode != EChannelMode.Live && mode == EChannelMode.Live;
                DateOnly? today = null;
                if (goingLive)
                {
                    var state = await _stateStore.GetAsync(ct);
                    var authOk = codeChanged || keyChanged ? null : state?.LastAuthOk;
                    var hasDefaults = row is { BookingStatusId: not null, PartnerId: not null, PaymentId: not null };
                    if (ChannelConfigRules.NotReady(true, authOk, mappings.Count, hasDefaults) is { } missing)
                        return Reject(missing, nameof(model.Mode));
                    today = await TodayAsync(ct);
                    if (today is null)
                        return Reject(ChannelConfigRules.MsgNoSystemDate, nameof(model.Mode));
                }

                if (!codeChanged && !keyChanged && oldMode == mode)
                    return Done();

                var connection = await EnsureRowsAsync(ct);
                connection.PropertyCode = code;
                connection.Mode = mode;
                if (keyChanged)
                    _connections.OverwriteAuthKey(connection, key);
                Stamp(connection);

                var lines = new List<string>();
                if (codeChanged)
                    lines.Add($"Mã trên Hotel Link: {Text(oldCode)} → {Text(code)}");
                if (keyChanged)
                    lines.Add("Khoá xác thực: đã đổi");
                if (oldMode != mode)
                    lines.Add($"Chế độ: {oldMode.ToDisplayName()} → {mode.ToDisplayName()}");
                await LogAsync(connection, lines);
                await _connections.SaveChangesAsync(ct);

                if (codeChanged || keyChanged)
                    await _stateStore.ResetAuthAsync(clearCatalog: codeChanged, ct);
                if (goingLive)
                {
                    await _stateStore.SetFirstLivePullDoneAsync(false, ct);
                    await EnqueueAsync(hotelId, mappings.Select(x => x.RoomTypeId), today!.Value, connection.PushDays, ChannelConfigRules.SourceFull, ct);
                }

                return Done();
            }, IsolationLevel.Serializable, ct);
        }
        catch (DbUpdateConcurrencyException) { return CatalogEditStamp.StateChanged<bool>(); }
        catch (Exception ex) when (IsConflict(ex)) { return Reject(ChannelConfigRules.MsgConflict); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    // ── GHÉP LOẠI PHÒNG ──────────────────────────────────

    public async Task<APIResponse<bool>> SaveRoomMap(SaveChannelRoomMapCommand model, CancellationToken ct = default)
    {
        var saved = await SaveRoomMapCoreAsync(model, ct);
        // Ghép vừa đổi ⇒ dòng đẩy bị từ chối được thử lại (loại đã bỏ ghép thì lượt đẩy bỏ qua và đóng).
        if (saved.Status)
            await ChannelFailedRows.RequeueAsync(_changes, null, userAction: true, ct);
        return saved;
    }

    private async Task<APIResponse<bool>> SaveRoomMapCoreAsync(SaveChannelRoomMapCommand model, CancellationToken ct)
    {
        try
        {
            var lines = model.Lines ?? [];
            if (lines.Count == 0)
                return Reject("Chưa có dòng ghép nào", nameof(model.Lines));
            if (lines.Select(x => x.RoomTypeId).Distinct().Count() != lines.Count)
                return Reject("Một loại phòng xuất hiện ở hai dòng", nameof(model.Lines));

            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var row = await _connections.GetRowAsync(ct);
                if (IsStale(row, model.ExpectedUpdatedDate))
                    return CatalogEditStamp.StateChanged<bool>();
                if (row is null || string.IsNullOrEmpty(row.PropertyCode) || !row.HasAuthKey)
                    return Reject(ChannelConfigRules.MsgSaveConnectionFirst);

                var catalog = Catalog(await _stateStore.GetAsync(ct)).ToDictionary(x => x.Code, x => x.Name, StringComparer.Ordinal);
                var types = (await _roomTypes.GetAllAsync(x => x.Id > 0, ct)).ToDictionary(x => x.Id);
                var quotas = await QuotasAsync(ct);
                var current = (await _maps.SearchAsync(false, x => x.Id > 0, cancellationToken: ct)).ToDictionary(x => x.RoomTypeId);

                var wanted = current.ToDictionary(x => x.Key, x => x.Value.ChannelRoomCode);
                foreach (var line in lines)
                {
                    var code = line.ChannelRoomCode?.Trim() ?? string.Empty;
                    current.TryGetValue(line.RoomTypeId, out var old);
                    var quota = quotas.GetValueOrDefault(line.RoomTypeId);
                    if (!types.TryGetValue(line.RoomTypeId, out var type) || (old is null && code.Length > 0 && (!type.Status || quota == 0)))
                        return Reject(ChannelConfigRules.MsgUnknownRoomType, $"code_{line.RoomTypeId}");
                    if (code.Length == 0)
                    {
                        wanted.Remove(line.RoomTypeId);
                        continue;
                    }

                    if (code != old?.ChannelRoomCode && !catalog.ContainsKey(code))
                        return Reject(ChannelConfigRules.MsgUnknownRoom, $"code_{line.RoomTypeId}");
                    var reserve = line.ReserveRooms ?? 0;
                    if (reserve < 0 || reserve > quota)
                        return Reject($"Số giữ lại phải từ 0 đến {quota}", $"keep_{line.RoomTypeId}");
                    wanted[line.RoomTypeId] = code;
                }

                var duplicated = wanted.GroupBy(x => x.Value, StringComparer.Ordinal).FirstOrDefault(x => x.Count() > 1);
                if (duplicated is not null)
                {
                    var target = lines.Last(x => duplicated.Any(d => d.Key == x.RoomTypeId));
                    return Reject(ChannelConfigRules.MsgDuplicateRoom, $"code_{target.RoomTypeId}");
                }

                var removed = new List<ChannelRoomMap>();
                var updated = new List<(ChannelRoomMap Map, string Code, string Name, int Reserve)>();
                var added = new List<ChannelRoomMap>();
                var logs = new List<string>();
                var push = new List<int>();
                foreach (var line in lines)
                {
                    current.TryGetValue(line.RoomTypeId, out var old);
                    if (!wanted.TryGetValue(line.RoomTypeId, out var code))
                    {
                        if (old is null)
                            continue;
                        removed.Add(old);
                        logs.Add(MapLog(types[line.RoomTypeId].Name, old.ChannelRoomName, null, old.ReserveRooms, 0));
                        continue;
                    }

                    var reserve = line.ReserveRooms ?? 0;
                    if (old is not null && old.ChannelRoomCode == code && old.ReserveRooms == reserve)
                        continue;
                    var name = catalog.TryGetValue(code, out var latest) ? latest : old?.ChannelRoomName ?? code;
                    logs.Add(MapLog(types[line.RoomTypeId].Name, old?.ChannelRoomName, name, old?.ReserveRooms ?? 0, reserve));
                    push.Add(line.RoomTypeId);
                    if (old is null)
                        added.Add(new ChannelRoomMap
                        {
                            RoomTypeId = line.RoomTypeId, ChannelRoomCode = code, ChannelRoomName = name, ReserveRooms = reserve,
                            CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
                        });
                    else
                        updated.Add((old, code, name, reserve));
                }

                if (logs.Count == 0)
                    return Done();

                DateOnly? today = null;
                if (row.Mode == EChannelMode.Live && push.Count > 0)
                {
                    today = await TodayAsync(ct);
                    if (today is null)
                        return Reject(ChannelConfigRules.MsgNoSystemDate);
                }

                var connection = await EnsureRowsAsync(ct);
                Stamp(connection);
                // Hai bước: bỏ dòng và đặt mã tạm trước, để hai loại đổi mã cho nhau không vấp chỉ mục duy nhất.
                foreach (var map in removed)
                    _maps.Delete(map);
                foreach (var (map, code, _, _) in updated)
                {
                    if (map.ChannelRoomCode != code)
                        map.ChannelRoomCode = $"~{map.Id}";
                }
                await _maps.SaveChangesAsync(ct);

                foreach (var (map, code, name, reserve) in updated)
                {
                    map.ChannelRoomCode = code;
                    map.ChannelRoomName = name;
                    map.ReserveRooms = reserve;
                    map.UpdatedDate = AppClock.Now;
                    map.UpdatedUser = _currentUser.UserId;
                }
                foreach (var map in added)
                    await _maps.AddAsync(map, ct);
                await LogAsync(connection, logs);
                await _maps.SaveChangesAsync(ct);

                if (today is { } from)
                    await EnqueueAsync(hotelId, push, from, row.PushDays, ChannelConfigRules.SourceMap, ct);
                await _requeue.RequeueMissingRoomMapAsync(ct);
                return Done();
            }, IsolationLevel.Serializable, ct);
        }
        catch (DbUpdateConcurrencyException) { return CatalogEditStamp.StateChanged<bool>(); }
        catch (Exception ex) when (IsConflict(ex)) { return Reject(ChannelConfigRules.MsgConflict); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    // ── MẶC ĐỊNH CHO ĐƠN ─────────────────────────────────

    public async Task<APIResponse<bool>> SaveDefaults(SaveChannelDefaultsCommand model, CancellationToken ct = default)
    {
        try
        {
            if (model.BookingStatusId is not { } bookingStatusId)
                return Reject("Chọn nguồn đặt phòng", nameof(model.BookingStatusId));
            if (model.PartnerId is not { } partnerId)
                return Reject("Chọn đối tác", nameof(model.PartnerId));
            if (model.PaymentId is not { } paymentId)
                return Reject("Chọn hình thức thanh toán", nameof(model.PaymentId));

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var row = await _connections.GetRowAsync(ct);
                if (IsStale(row, model.ExpectedUpdatedDate))
                    return CatalogEditStamp.StateChanged<bool>();

                // Truy vấn theo ĐIỀU KIỆN đã lọc khách sạn: bản ghi khách sạn khác coi như không có (NOT_FOUND dưới ô).
                var source = await _bookingStatuses.FirstOrDefaultAsync(x => x.Id == bookingStatusId && x.Status, cancellationToken: ct);
                if (source is null)
                    return Reject(ChannelConfigRules.MsgDefaultUnavailable, nameof(model.BookingStatusId));
                var partner = await _partners.FirstOrDefaultAsync(x => x.Id == partnerId && x.Status, cancellationToken: ct);
                if (partner is null)
                    return Reject(ChannelConfigRules.MsgDefaultUnavailable, nameof(model.PartnerId));
                var payment = await _payments.FirstOrDefaultAsync(x => x.Id == paymentId && x.Status, cancellationToken: ct);
                if (payment is null)
                    return Reject(ChannelConfigRules.MsgDefaultUnavailable, nameof(model.PaymentId));

                if (row?.BookingStatusId == bookingStatusId && row.PartnerId == partnerId && row.PaymentId == paymentId)
                    return Done();

                var lines = new List<string>();
                if (row?.BookingStatusId != bookingStatusId)
                {
                    var oldId = row?.BookingStatusId;
                    var old = oldId is null ? null : (await _bookingStatuses.FirstOrDefaultAsync(x => x.Id == oldId, cancellationToken: ct))?.Name;
                    lines.Add($"Nguồn đặt phòng mặc định: {Text(old)} → {Text(source.Name)}");
                }
                if (row?.PartnerId != partnerId)
                {
                    var oldId = row?.PartnerId;
                    var old = oldId is null ? null : (await _partners.FirstOrDefaultAsync(x => x.Id == oldId, cancellationToken: ct))?.Name;
                    lines.Add($"Đối tác mặc định: {Text(old)} → {Text(partner.Name)}");
                }
                if (row?.PaymentId != paymentId)
                {
                    var oldId = row?.PaymentId;
                    var old = oldId is null ? null : (await _payments.FirstOrDefaultAsync(x => x.Id == oldId, cancellationToken: ct))?.Name;
                    lines.Add($"Hình thức thanh toán mặc định: {Text(old)} → {Text(payment.Name)}");
                }

                var connection = await EnsureRowsAsync(ct);
                connection.BookingStatusId = bookingStatusId;
                connection.PartnerId = partnerId;
                connection.PaymentId = paymentId;
                Stamp(connection);
                await LogAsync(connection, lines);
                await _connections.SaveChangesAsync(ct);
                await _requeue.RequeueMissingDefaultsAsync(ct);
                return Done();
            }, IsolationLevel.Serializable, ct);
        }
        catch (DbUpdateConcurrencyException) { return CatalogEditStamp.StateChanged<bool>(); }
        catch (Exception ex) when (IsConflict(ex)) { return Reject(ChannelConfigRules.MsgConflict); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    // ── LỊCH CHẠY ────────────────────────────────────────

    public async Task<APIResponse<bool>> SaveSchedule(SaveChannelScheduleCommand model, CancellationToken ct = default)
    {
        try
        {
            if (model.PushEnabled is not { } pushEnabled)
                return Reject("Chọn bật hay tắt tự đẩy", nameof(model.PushEnabled));
            if (model.PushIntervalMinutes is not (>= 1 and <= 1440))
                return Reject("Chu kỳ đẩy phải từ 1 đến 1440 phút", nameof(model.PushIntervalMinutes));
            if (model.PushDays is not (>= 1 and <= 720))
                return Reject("Số ngày đẩy trước phải từ 1 đến 720", nameof(model.PushDays));
            if (model.PullEnabled is not { } pullEnabled)
                return Reject("Chọn bật hay tắt tự kéo", nameof(model.PullEnabled));
            if (model.PullIntervalMinutes is not (>= 1 and <= 1440))
                return Reject("Chu kỳ kéo đơn phải từ 1 đến 1440 phút", nameof(model.PullIntervalMinutes));
            if (model.PullLookbackDays is not (>= 1 and <= 30))
                return Reject("Số ngày lấy lùi phải từ 1 đến 30", nameof(model.PullLookbackDays));

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (IsStale(await _connections.GetRowAsync(ct), model.ExpectedUpdatedDate))
                    return CatalogEditStamp.StateChanged<bool>();

                var connection = await EnsureRowsAsync(ct);
                var lines = new List<string>();
                Change(lines, "Tự đẩy theo lịch", Flag(connection.PushEnabled), Flag(pushEnabled));
                Change(lines, "Chu kỳ đẩy (phút)", connection.PushIntervalMinutes, model.PushIntervalMinutes.Value);
                Change(lines, "Số ngày đẩy trước", connection.PushDays, model.PushDays.Value);
                Change(lines, "Tự kéo đơn", Flag(connection.PullEnabled), Flag(pullEnabled));
                Change(lines, "Chu kỳ kéo đơn (phút)", connection.PullIntervalMinutes, model.PullIntervalMinutes.Value);
                Change(lines, "Số ngày lấy lùi", connection.PullLookbackDays, model.PullLookbackDays.Value);
                if (lines.Count == 0)
                    return Done();

                connection.PushEnabled = pushEnabled;
                connection.PushIntervalMinutes = model.PushIntervalMinutes.Value;
                connection.PushDays = model.PushDays.Value;
                connection.PullEnabled = pullEnabled;
                connection.PullIntervalMinutes = model.PullIntervalMinutes.Value;
                connection.PullLookbackDays = model.PullLookbackDays.Value;
                Stamp(connection);
                await LogAsync(connection, lines);
                await _connections.SaveChangesAsync(ct);
                return Done();
            }, cancellationToken: ct);
        }
        catch (DbUpdateConcurrencyException) { return CatalogEditStamp.StateChanged<bool>(); }
        catch (Exception ex) when (IsConflict(ex)) { return Reject(ChannelConfigRules.MsgConflict); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    // ── GỌI HOTEL LINK ───────────────────────────────────

    public async Task<APIResponse<bool>> TestConnection(CancellationToken ct = default)
    {
        try
        {
            var call = await CallRoomTypesAsync("test", ct);
            if (call.Refusal is not null)
                return Reject(call.Refusal);

            var result = call.Result!;
            var current = await RecordCallAsync(call.Credential!, async () =>
            {
                if (result.Ok)
                    await _stateStore.SetAuthAsync(true, ct);
                else if (MarksBroken(result))
                    await _stateStore.SetAuthAsync(false, ct);
            }, ct);

            await WriteSyncLogAsync(ChannelConfigRules.ScopeTest, result, result.Data?.Rooms?.Count ?? 0, call.DurationMs, ct);
            if (!current)
                return Reject(ChannelConfigRules.MsgChangedDuringCall);
            return result.Ok ? Done() : Reject(ChannelConfigRules.LinkFailure(result));
        }
        catch (Exception ex) when (IsConflict(ex)) { return Reject(ChannelConfigRules.MsgChangedDuringCall); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    public async Task<APIResponse<List<ChannelRoomOptionDTO>>> FetchRoomTypes(CancellationToken ct = default)
    {
        try
        {
            var call = await CallRoomTypesAsync("catalog", ct);
            if (call.Refusal is not null)
                return NoRooms(call.Refusal);

            var result = call.Result!;
            var rooms = (result.Data?.Rooms ?? [])
                .Where(x => !string.IsNullOrWhiteSpace(x.RoomId) && x.RoomId.Trim().Length <= ChannelRoomMap.CodeMaxLength)
                .Select(x => new ChannelRoomOptionDTO { Code = x.RoomId!.Trim(), Name = RoomName(x) })
                .DistinctBy(x => x.Code, StringComparer.Ordinal)
                .ToList();
            var current = await RecordCallAsync(call.Credential!, async () =>
            {
                if (result.Ok)
                {
                    await _stateStore.SetRoomCatalogAsync(JsonSerializer.Serialize(rooms, CatalogJson), ct);
                    await _stateStore.SetAuthAsync(true, ct);
                }
                else if (MarksBroken(result))
                    await _stateStore.SetAuthAsync(false, ct);
            }, ct);

            await WriteSyncLogAsync(ChannelConfigRules.ScopeFetch, result, rooms.Count, call.DurationMs, ct);
            if (!current)
                return NoRooms(ChannelConfigRules.MsgChangedDuringCall);
            return result.Ok ? APIResponseWith<List<ChannelRoomOptionDTO>>.StatusOk(rooms) : NoRooms(ChannelConfigRules.LinkFailure(result));
        }
        catch (Exception ex) when (IsConflict(ex)) { return NoRooms(ChannelConfigRules.MsgChangedDuringCall); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ChannelRoomOptionDTO>>(ex); }
    }

    private static APIResponse<List<ChannelRoomOptionDTO>> NoRooms(string message)
        => APIResponseWith<List<ChannelRoomOptionDTO>>.WithMessage(false, message);

    /// <summary>Kết nối hỏng: khoá khách sạn bị từ chối, hoặc Hotel Link trả lời <c>result = false</c> cho lệnh chỉ mang khoá. Lỗi mạng và tài khoản API chung bị từ chối thì không kết luận gì.</summary>
    private static bool MarksBroken<T>(HotelLinkResult<T> result)
        => result.Refused || (result.Error == HotelLinkErrorKind.XacThuc && !result.AccountRejected);

    /// <summary>Ghi kết quả CHỈ khi mã khách sạn và khoá vẫn là bản đã dùng để gọi; trả <c>false</c> = đã đổi, không ghi gì.</summary>
    private async Task<bool> RecordCallAsync(HotelLinkCredential used, Func<Task> write, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await _transaction.ExecuteInTransactionAsync(async () =>
                {
                    var row = await _connections.GetRowAsync(ct);
                    if (row?.PropertyCode != used.PropertyCode || await ReadKeyAsync(ct) != used.AuthKey)
                        return false;
                    await write();
                    return true;
                }, IsolationLevel.Serializable, ct);
            }
            catch (Exception ex) when (attempt < 3 && IsConflict(ex))
            {
                // Hai lệnh gọi Hotel Link kết thúc cùng lúc giành nhau dòng tình trạng: đọc lại rồi ghi lại.
            }
        }
    }

    private async Task<(string? Refusal, HotelLinkCredential? Credential, HotelLinkResult<HotelLinkRoomList>? Result, int DurationMs)> CallRoomTypesAsync(string action, CancellationToken ct)
    {
        if (!_channel.Available)
            return (HotelRules.ChannelSyncUnavailableMessage, null, null, 0);
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var row = await _connections.GetRowAsync(ct);
        if (row is null || string.IsNullOrEmpty(row.PropertyCode) || !row.HasAuthKey)
            return (ChannelConfigRules.MsgSaveConnectionFirst, null, null, 0);
        if (await ReadKeyAsync(ct) is not { } key)
            return (ChannelConfigRules.MsgSecretUnreadable, null, null, 0);
        if (!_throttle.TryEnter(hotelId, action))
            return (ChannelConfigRules.MsgThrottled, null, null, 0);

        var credential = new HotelLinkCredential(hotelId, row.PropertyCode, key);
        var watch = Stopwatch.StartNew();
        var result = await _link.GetRoomTypesAsync(credential, ct);
        return (null, credential, result, (int)watch.ElapsedMilliseconds);
    }

    private Task WriteSyncLogAsync(string scope, HotelLinkResult<HotelLinkRoomList> result, int count, int durationMs, CancellationToken ct)
        => _syncLog.WriteAsync(new ChannelSyncLogEntry
        {
            Operation = EChannelSyncOp.Catalog,
            Result = result.Ok ? EChannelSyncResult.Success : EChannelSyncResult.Failed,
            Scope = scope,
            ItemCount = count,
            ErrorCode = result.Error?.Code(),
            Message = result.Ok ? $"Nhận {count} loại phòng" : result.Message,
            RequestPayload = result.RequestPayload,
            ResponsePayload = result.ResponsePayload,
            DurationMs = durationMs,
        }, ct);

    // ── DÙNG CHUNG ───────────────────────────────────────

    /// <summary>Tạo dòng cấu hình và tình trạng nếu chưa có (R-16-01-1); trả dòng cấu hình ĐANG THEO DÕI, không đọc khoá.</summary>
    private async Task<ChannelConnection> EnsureRowsAsync(CancellationToken ct)
    {
        var connection = await _connections.LoadForWriteAsync(ct);
        var added = false;
        if (connection is null)
        {
            connection = new ChannelConnection
            {
                WebhookKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_'),
                CreatedDate = AppClock.Now,
                CreatedUser = _currentUser.UserId,
            };
            await _connections.AddAsync(connection, ct);
            added = true;
        }

        if (!await _states.AnyAsync(x => x.Id > 0, ct))
        {
            await _states.AddAsync(new ChannelConnectionState { CreatedDate = AppClock.Now, CreatedUser = 0 }, ct);
            added = true;
        }

        if (added)
            await _connections.SaveChangesAsync(ct);
        return connection;
    }

    private async Task EnqueueAsync(int hotelId, IEnumerable<int> roomTypeIds, DateOnly today, int pushDays, string source, CancellationToken ct)
    {
        // Hàng đợi chỉ ghi khi khách sạn đang bật kênh bán (DDL ChannelChange); lúc bật lại job đối soát soát toàn cửa sổ.
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        if (hotel?.ChannelSyncEnabled != true)
            return;

        var now = AppClock.Now;   // [giờ-thật] mốc xếp hàng
        var rows = roomTypeIds.Distinct().Select(id => new ChannelChange
        {
            RoomTypeId = id, HotelId = hotelId, DateFrom = today, DateTo = today.AddDays(pushDays - 1), SourceEventCode = source,
            Status = EChannelChangeStatus.Pending, NextAttemptAt = now, CreatedDate = now,
        }).ToList();
        if (rows.Count == 0)
            return;
        await _changes.AddRangeAsync(rows, ct);
        await _changes.SaveChangesAsync(ct);
    }

    private async Task<DateOnly?> TodayAsync(CancellationToken ct)
        => await _timeSystem.GetAsync(ct) is { } system ? DateOnly.FromDateTime(system.Date) : null;

    /// <summary>Quỹ phòng theo loại: phòng đang Sử dụng ở khu vực cho thuê — cùng cách đếm của <see cref="ReservationAvailability"/>.</summary>
    private async Task<Dictionary<int, int>> QuotasAsync(CancellationToken ct)
    {
        var rental = (await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct)).Select(x => x.Id).ToHashSet();
        return (await _rooms.GetAllAsync(x => x.Status, ct)).Where(x => rental.Contains(x.ZoneId))
            .GroupBy(x => x.RoomTypeId).ToDictionary(x => x.Key, x => x.Count());
    }

    private async Task<List<ChannelRoomMapRowDTO>> RoomRowsAsync(CancellationToken ct)
    {
        var maps = (await _maps.GetAllAsync(x => x.Id > 0, ct)).ToDictionary(x => x.RoomTypeId);
        var quotas = await QuotasAsync(ct);
        return (await _roomTypes.GetAllAsync(x => x.Id > 0, ct))
            .Where(x => maps.ContainsKey(x.Id) || (x.Status && quotas.GetValueOrDefault(x.Id) > 0))
            .OrderBy(x => x.Order).ThenBy(x => x.Name)
            .Select(x =>
            {
                maps.TryGetValue(x.Id, out var map);
                return new ChannelRoomMapRowDTO
                {
                    RoomTypeId = x.Id, RoomTypeName = x.Name, RoomCount = quotas.GetValueOrDefault(x.Id),
                    ChannelRoomCode = map?.ChannelRoomCode, ChannelRoomName = map?.ChannelRoomName, ReserveRooms = map?.ReserveRooms ?? 0,
                };
            })
            .ToList();
    }

    private static List<ChannelRoomOptionDTO> Catalog(ChannelConnectionState? state)
        => string.IsNullOrEmpty(state?.RoomCatalogJson) ? [] : JsonSerializer.Deserialize<List<ChannelRoomOptionDTO>>(state.RoomCatalogJson, CatalogJson) ?? [];

    private static string RoomName(HotelLinkRoom room)
    {
        var name = string.IsNullOrWhiteSpace(room.Name) ? room.RoomCode ?? room.RoomId! : room.Name.Trim();
        return name.Length > ChannelRoomMap.NameMaxLength ? name[..ChannelRoomMap.NameMaxLength] : name;
    }

    private async Task<string?> ReadKeyAsync(CancellationToken ct)
    {
        try
        {
            return await _connections.ReadAuthKeyAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && EInvoiceSecretUnreadableException.IsCausedByKey(ex))
        {
            _logger.LogError("Không giải mã được khoá xác thực Hotel Link đã lưu ({Failure})", ex.GetType().Name);
            return null;
        }
    }

    private bool CanEdit()
    {
        var role = (_currentUser.RoleCode ?? string.Empty).Trim();
        var departmentId = _currentUser.DepartmentId;
        if (role.Length == 0 || departmentId <= 0)
            return false;
        var hashes = _users.GetRoleActionHashes(_currentUser.UserId, role, departmentId);
        return hashes is not null && new WorkItemContext(_currentUser.UserId, role, departmentId, hashes).Can("ChannelConfig", "Edit");
    }

    private string WebhookUrl(string key, string requestBaseUrl)
    {
        var root = string.IsNullOrWhiteSpace(_options.PublicBaseUrl) ? requestBaseUrl : _options.PublicBaseUrl.Trim();
        return $"{root.TrimEnd('/')}/api/main/ChannelWebhook/{key}";
    }

    /// <summary>Mốc lệch: người khác đã lưu một trong bốn thẻ sau lúc trang được nạp.</summary>
    private static bool IsStale(ChannelConnectionRow? row, DateTime? expected)
        => row is null
            ? expected is not null
            : expected is null || !CatalogEditStamp.Matches(row.UpdatedDate, row.CreatedDate, expected.Value);

    private void Stamp(ChannelConnection connection)
    {
        connection.UpdatedDate = CatalogEditStamp.Next(connection.UpdatedDate, connection.CreatedDate);
        connection.UpdatedUser = _currentUser.UserId;
    }

    private async Task LogAsync(ChannelConnection connection, List<string> lines)
    {
        foreach (var line in lines)
            await _logService.AddLogAsync(connection.Id, line);
    }

    private static void Change<T>(List<string> lines, string label, T before, T after)
    {
        if (!EqualityComparer<T>.Default.Equals(before, after))
            lines.Add($"{label}: {before} → {after}");
    }

    private static string Flag(bool value) => ChangeLogText.FlagText(value, "Bật", "Tắt");

    private static string Text(string? value) => value is null ? "(trống)" : ChangeLogText.Quote(value);

    private static string MapLog(string roomType, string? before, string? after, int reserveBefore, int reserveAfter)
        => $"{roomType}: {before ?? "Không đồng bộ"} → {after ?? "Không đồng bộ"}, giữ lại {reserveBefore} → {reserveAfter}";

    private static bool IsConflict(Exception ex)
        => (ex is DbUpdateException update && update.IsUniqueViolation()) || (ex is not OperationCanceledException && ConcurrentWriteConflict.IsConflict(ex));

    private static APIResponse<bool> Done() => APIResponseWith<bool>.StatusOk(true);

    private static APIResponse<bool> Reject(string message, string? field = null)
        => field is null ? APIResponseWith<bool>.WithMessage(false, message) : APIResponseWith<bool>.WithMessage(false, message, field);
}

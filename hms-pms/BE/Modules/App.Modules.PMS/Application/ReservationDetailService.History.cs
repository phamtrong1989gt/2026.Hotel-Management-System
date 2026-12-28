using System.Globalization;
using App.Modules.PMS.Application.Command;
using PTCore.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>B5 — tab Lịch sử gộp các nguồn của hộp chi tiết đơn (ui-design-detail 2.6; DT-6; thao tác tiền #157).</summary>
public partial class ReservationDetailService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Nguồn: <c>adm.Log</c> Object Reservation / ObjectId = đơn (A-67 — LOG + PRICE, cần ActivityLogs/Index), nhật ký Folio của các giao dịch của đơn (MONEY, quyền Detail), RoomMoveHistory của mọi phòng-đơn của đơn (MOVE, quyền Detail), BatchOperation của đơn
    /// tiền tố M06-BATCH_ (BATCH, cần BatchLog). Thứ tự (thời điểm ↓, nguồn ↓, Id ↓); mỗi nguồn đọc tối đa take + 1 dòng SAU con trỏ, gộp, cắt take.
    /// [Side-effect] Chỉ đọc: tối đa một truy vấn mỗi nguồn + nhãn phòng + đếm dòng lô (GROUP BY) — không N+1.
    /// </remarks>
    public async Task<APIResponse<ReservationHistoryPageDTO>> GetHistory(ReservationHistoryQuery query, bool canReadLog, bool canReadBatch, CancellationToken ct = default)
    {
        try
        {
            var allowed = new List<string>();
            if (canReadLog)
                allowed.Add(ReservationHistoryRules.KindLog);
            allowed.Add(ReservationHistoryRules.KindMoney);   // quyền xem đơn là đủ — cùng mức tab «Giao dịch» (dev 2026-12-11, #157)
            if (canReadLog)
                allowed.Add(ReservationHistoryRules.KindPrice);
            allowed.Add(ReservationHistoryRules.KindMove);
            if (canReadBatch)
                allowed.Add(ReservationHistoryRules.KindBatch);
            var (kinds, kindError) = ReservationHistoryRules.ParseKinds(query.Kinds, allowed);
            if (kindError is not null)
                return APIResponseWith<ReservationHistoryPageDTO>.WithMessage(false, kindError, nameof(query.Kinds));
            (DateTime At, int Rank, int Id)? cursor = null;
            if (!string.IsNullOrWhiteSpace(query.Cursor))
            {
                if (!ReservationHistoryRules.TryParseCursor(query.Cursor, out var parsed))
                    return APIResponseWith<ReservationHistoryPageDTO>.WithMessage(false, ReservationHistoryRules.MsgCursorInvalid, nameof(query.Cursor));
                cursor = parsed;
            }

            var take = query.Take <= 0 ? ReservationHistoryRules.DefaultTake : Math.Min(query.Take, ReservationHistoryRules.MaxTake);
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == query.ReservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ReservationHistoryPageDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
            if (query.ReservationRoomId is { } onlyRoom && rooms.All(x => x.Id != onlyRoom))
                return APIResponseWith<ReservationHistoryPageDTO>.WithMessage(false, ReservationPriceGridRules.MsgRoomNotInReservation, nameof(query.ReservationRoomId));
            var codes = await RoomCodesAsync(rooms, ct);
            var labels = await HistoryRoomLabelsAsync(rooms, codes, ct);

            var merged = new List<(ReservationHistoryItemDTO Item, int Rank, int Id)>();
            merged.AddRange(await LogItemsAsync(reservation.Id, kinds, query.ReservationRoomId, cursor, take, labels, ct));
            if (kinds.Contains(ReservationHistoryRules.KindMoney))
                merged.AddRange(await MoneyItemsAsync(reservation.Id, rooms, query.ReservationRoomId, cursor, take, labels, ct));
            if (kinds.Contains(ReservationHistoryRules.KindMove))
                merged.AddRange(await MoveItemsAsync(rooms, query.ReservationRoomId, cursor, codes, labels, ct));
            if (kinds.Contains(ReservationHistoryRules.KindBatch))
                merged.AddRange(await BatchItemsAsync(reservation.Id, query.ReservationRoomId, cursor, ct));

            var ordered = merged.OrderByDescending(x => x.Item.At).ThenByDescending(x => x.Rank).ThenByDescending(x => x.Id).ToList();
            var pageItems = ordered.Take(take).ToList();
            var items = pageItems.Select(x => x.Item).ToList();
            await _userMapping.MapUserObjectsAsync<ReservationHistoryItemDTO, MinApplicationUserDTO>(items);
            var last = pageItems.LastOrDefault();
            var hasMore = ordered.Count > take;
            return APIResponseWith<ReservationHistoryPageDTO>.StatusOk(new ReservationHistoryPageDTO
            {
                ReservationId = reservation.Id, Items = items, HasMore = hasMore, AllowedKinds = allowed,
                NextCursor = hasMore && last.Item is not null ? ReservationHistoryRules.Cursor(last.Item.At, last.Rank, last.Id) : null,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationHistoryPageDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nhãn cột «Phòng» của tab Lịch sử — đã xếp ⇒ «P.301»; chưa xếp ⇒ «Chưa xếp · Deluxe · 2» (tên loại + số thứ tự trong đơn theo Id tăng dần — cùng mẫu với <c>unassignedRoomText</c> / <c>roomOrdinal</c> của giao diện), KHÔNG hiện Id (A-241).
    /// Tham số: <paramref name="rooms"/> — mọi phòng-đơn của đơn; <paramref name="codes"/> — mã phòng theo Id phòng; <paramref name="ct"/> — token huỷ. Trả về: nhãn theo Id phòng-đơn.
    /// Tác dụng phụ: một lần đọc tên loại phòng, CHỈ khi có phòng chưa xếp.
    /// </summary>
    private async Task<Dictionary<int, string>> HistoryRoomLabelsAsync(IReadOnlyCollection<ReservationRoom> rooms, IReadOnlyDictionary<int, string> codes, CancellationToken ct)
    {
        string? CodeOf(ReservationRoom x) => x.RoomId is { } physical ? codes.GetValueOrDefault(physical) : null;
        var typeIds = rooms.Where(x => CodeOf(x) is null).Select(x => x.RoomTypeId).Distinct().ToList();
        var types = typeIds.Count == 0 || _roomTypeNames is null ? [] : (await _roomTypeNames.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        return rooms.OrderBy(x => x.Id)
            .Select((x, index) => (x.Id, Label: CodeOf(x) is { } code ? $"P.{code}" : $"Chưa xếp · {types.GetValueOrDefault(x.RoomTypeId) ?? "—"} · {index + 1}"))
            .ToDictionary(x => x.Id, x => x.Label);
    }

    /// <summary>Mục LOG / PRICE từ adm.Log của đơn — MỘT truy vấn (lọc tiền tố, phòng-đơn, con trỏ ở SQL), tối đa take + 1 dòng.</summary>
    private async Task<List<(ReservationHistoryItemDTO, int, int)>> LogItemsAsync(int reservationId, IReadOnlySet<string> kinds, int? roomId, (DateTime At, int Rank, int Id)? cursor, int take,
        IReadOnlyDictionary<int, string> labels, CancellationToken ct)
    {
        var wantLog = kinds.Contains(ReservationHistoryRules.KindLog);
        var wantPrice = kinds.Contains(ReservationHistoryRules.KindPrice);
        if (!wantLog && !wantPrice)
            return [];
        IReadOnlyCollection<string>? include = wantLog ? null : ReservationHistoryRules.PricePrefixes;
        var exclude = wantPrice ? ReservationHistoryRules.LogExcludedPrefixes.ToList() : [.. ReservationHistoryRules.LogExcludedPrefixes, .. ReservationHistoryRules.PricePrefixes];
        (DateTime At, int Id)? before = null;
        if (cursor is { } c)
            before = c.Rank == ReservationHistoryRules.RankLog ? (c.At, c.Id) : c.Rank < ReservationHistoryRules.RankLog ? (c.At, int.MinValue) : (c.At, int.MaxValue);
        var rows = await _logs.ListForReservationAsync(reservationId, include, exclude, roomId is { } r ? ReservationHistoryRules.RoomTokens(r) : null, before, false, take + 1, ct);
        return rows.Select(log =>
        {
            var (action, rrId, detail, changes, reason) = ReservationHistoryRules.ParseLog(log.Action);
            var isPrice = ReservationHistoryRules.PricePrefixes.Any(p => log.Action.StartsWith(p, StringComparison.Ordinal));
            return (new ReservationHistoryItemDTO
            {
                Key = "LOG-" + log.Id.ToString(CultureInfo.InvariantCulture), At = log.CreatedDate, Kind = isPrice ? ReservationHistoryRules.KindPrice : ReservationHistoryRules.KindLog,
                Action = action, Title = ReservationHistoryRules.TitleOf(action), ReservationRoomId = rrId, RoomLabel = rrId is { } id ? labels.GetValueOrDefault(id) : null,
                Detail = detail, Changes = changes, Reason = reason, CreatedUser = log.SystemUserId,
            }, ReservationHistoryRules.RankLog, log.Id);
        }).ToList();
    }

    /// <summary>
    /// Mục MONEY từ nhật ký Folio: một lần đọc giao dịch của đơn + một lần đọc nhật ký (có trần), gom thành thao tác rồi lọc phòng / con trỏ trong bộ nhớ. Cùng bảng <c>adm.Log</c> với mục LOG nên dùng chung hạng và Id.
    /// </summary>
    private async Task<List<(ReservationHistoryItemDTO, int, int)>> MoneyItemsAsync(int reservationId, IReadOnlyCollection<ReservationRoom> rooms, int? roomId, (DateTime At, int Rank, int Id)? cursor, int take,
        IReadOnlyDictionary<int, string> labels, CancellationToken ct)
    {
        var rows = (await _folioTransactions.ListAllAsync(reservationId, ct)).ToDictionary(x => x.Id);
        if (rows.Count == 0)
            return [];
        var lines = await _logs.ListMoneyLinesAsync(reservationId, rows.Keys, ReservationHistoryRules.MaxMoneyLines, ct);
        var names = await PmsRoomLabels.LoadAsync(rooms, _rooms, _roomTypeNames, ct);
        return ReservationMoneyHistory.Build(lines, rows, names)
            .Where(x => (roomId is not { } only || x.Rooms.Contains(only)) && (cursor is not { } c || ReservationHistoryRules.IsAfter(x.At, ReservationHistoryRules.RankLog, x.Id, c)))
            .OrderByDescending(x => x.At).ThenByDescending(x => x.Id).Take(take + 1)
            .Select(x => (new ReservationHistoryItemDTO
            {
                Key = "MONEY-" + x.Id.ToString(CultureInfo.InvariantCulture), At = x.At, Kind = ReservationHistoryRules.KindMoney, Action = x.Action, Title = x.Title,
                ReservationRoomId = x.ReservationRoomId, RoomLabel = x.ReservationRoomId is { } id ? labels.GetValueOrDefault(id) : null,
                Detail = x.Detail, Reason = x.Reason, CreatedUser = x.UserId,
            }, ReservationHistoryRules.RankLog, x.Id))
            .ToList();
    }

    /// <summary>Mục MOVE từ RoomMoveHistory của các phòng-đơn của đơn (một truy vấn; ít dòng ⇒ lọc con trỏ trong bộ nhớ).</summary>
    private async Task<List<(ReservationHistoryItemDTO, int, int)>> MoveItemsAsync(IReadOnlyCollection<ReservationRoom> rooms, int? roomId, (DateTime At, int Rank, int Id)? cursor,
        Dictionary<int, string> codes, IReadOnlyDictionary<int, string> labels, CancellationToken ct)
    {
        var ids = roomId is { } only ? [only] : rooms.Select(x => x.Id).ToList();
        if (ids.Count == 0)
            return [];
        var moves = await _moves.GetAllAsync(x => ids.Contains(x.ReservationRoomId), ct);
        var missing = moves.SelectMany(x => new[] { x.FromRoomId, x.ToRoomId }).Where(x => !codes.ContainsKey(x)).Distinct().ToList();
        if (missing.Count > 0)
            foreach (var room in await _rooms.GetAllAsync(x => missing.Contains(x.Id), ct))
                codes[room.Id] = room.Code;
        return moves.Where(x => cursor is not { } c || ReservationHistoryRules.IsAfter(x.MovedDate, ReservationHistoryRules.RankMove, x.Id, c))
            .Select(x => (new ReservationHistoryItemDTO
            {
                Key = "MOVE-" + x.Id.ToString(CultureInfo.InvariantCulture), At = x.MovedDate, Kind = ReservationHistoryRules.KindMove, Action = "ChangeRoom", Title = ReservationHistoryRules.TitleOf("ChangeRoom"),
                ReservationRoomId = x.ReservationRoomId, RoomLabel = labels.GetValueOrDefault(x.ReservationRoomId),
                Detail = $"P.{codes.GetValueOrDefault(x.FromRoomId)} → P.{codes.GetValueOrDefault(x.ToRoomId)}",
                Changes = [new ReservationHistoryChangeDTO { Field = "RoomId", Label = ReservationHistoryRules.LabelOf("RoomId"), OldValue = codes.GetValueOrDefault(x.FromRoomId), NewValue = codes.GetValueOrDefault(x.ToRoomId) }],
                Reason = string.IsNullOrWhiteSpace(x.Reason) ? null : x.Reason, CreatedUser = x.CreatedUser,
            }, ReservationHistoryRules.RankMove, x.Id))
            .ToList();
    }

    /// <summary>Mục BATCH từ BatchOperation của đơn (tiền tố M06-BATCH_) — một truy vấn lô + (lọc phòng-đơn) một truy vấn dòng + đếm GROUP BY.</summary>
    private async Task<List<(ReservationHistoryItemDTO, int, int)>> BatchItemsAsync(int reservationId, int? roomId, (DateTime At, int Rank, int Id)? cursor, CancellationToken ct)
    {
        var batches = await _batches.GetAllAsync(x => x.ReservationId == reservationId && x.OperationType.StartsWith(ReservationBatchRules.TypePrefix), ct);
        if (roomId is { } only && batches.Count > 0)
        {
            var batchIds = batches.Select(x => x.Id).ToList();
            var touched = (await _batchItems.GetAllAsync(x => batchIds.Contains(x.BatchId) && x.TargetId == only, ct)).Select(x => x.BatchId).ToHashSet();
            batches = batches.Where(x => touched.Contains(x.Id)).ToList();
        }

        batches = batches.Where(x => cursor is not { } c || ReservationHistoryRules.IsAfter(x.CreatedDate, ReservationHistoryRules.RankBatch, x.Id, c)).ToList();
        if (batches.Count == 0)
            return [];
        var counts = await _batchCounts.CountBatchItemsAsync(batches.Select(x => x.Id).ToList(), ct);
        return batches.Select(x =>
        {
            var type = ReservationBatchRules.ParseType(x.OperationType);
            var (total, processed, errors) = counts.GetValueOrDefault(x.Id);
            return (new ReservationHistoryItemDTO
            {
                Key = "BATCH-" + x.Id.ToString(CultureInfo.InvariantCulture), At = x.CreatedDate, Kind = ReservationHistoryRules.KindBatch, Action = x.OperationType,
                Title = "Hàng loạt: " + (type is { } t ? t.ToDisplayName() : x.OperationType), Detail = string.Create(CultureInfo.InvariantCulture, $"{total} dòng; đã xử lý {processed}, lỗi {errors}"),
                CreatedUser = x.CreatedUser, BatchId = x.Id, BatchStatus = (int)x.Status, BatchTotal = total, BatchProcessed = processed, BatchErrors = errors,
            }, ReservationHistoryRules.RankBatch, x.Id);
        }).ToList();
    }
}

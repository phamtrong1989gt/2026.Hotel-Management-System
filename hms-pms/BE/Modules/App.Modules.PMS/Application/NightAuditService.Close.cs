using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐÓNG NGÀY (K23 <c>CloseDay</c>; F-11-02 R-11-02-28…48; TX-08) của <see cref="NightAuditService"/>.</summary>
public sealed partial class NightAuditService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự R-11-02-30…39: <c>RequestId</c> → tra <c>CommandRequest</c> (ERR-DUP / ERR-STATE cũ) → đầu vào → TX-08 { khoá độc quyền <c>TimeSystem</c> → khoá chia sẻ <c>Room</c> → NO_SYSTEM_DATE / ERR-DAY → GATE-05 (dừng ở Chặn đầu)
    /// → thiếu lý do mức R ⇒ ERR-STATE (lưu) → ghi }. Bị chặn ⇒ ra ngoài giao dịch chạy lại xem trước KHÔNG khoá, trả <c>GATE_BLOCKED</c> + danh sách đủ (R-11-02-38).
    /// [Side-effect] Lỗi khoá / ghi ⇒ rollback + EV-23 ngoài giao dịch (R-11-02-46); chặn / thiếu lý do / ERR-DAY / đầu vào KHÔNG EV-23 (R-11-02-47).
    /// </remarks>
    public async Task<APIResponse<NightAuditCommandResultDTO>> CloseDay(CloseDayCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        int? hotelId = null;
        try
        {
            if (requestId.Length == 0)
                return Reject(NightAuditRules.CodeRequestIdInvalid, NightAuditRules.MsgRequestIdInvalid, nameof(model.RequestId));
            if (CommandRequestGuard.ValidateRequestId<NightAuditCommandResultDTO>(requestId) is { } shape)
                return shape;

            var replay = await _guard.ReplayAsync<NightAuditCommandResultDTO>(requestId, NightAuditRules.MsgDataChanged, null, ct);
            if (replay is not null)
                return replay;

            if (ValidateClose(model, out var reasons) is { } invalid)
                return invalid;

            var hotel = await RequireHotelAsync(ct);
            hotelId = hotel.Id;
            var limits = Limits(hotel);
            var expected = model.ExpectedDate!.Value.Date;
            var attempt = await _transaction.ExecuteInTransactionAsync(() => RunCloseAsync(requestId, expected, NightAuditRules.Clean(model.Note), reasons, hotel, limits, ct), IsolationLevel.ReadCommitted, ct);
            if (attempt.Blocked)
                return await BlockedCloseAsync(attempt, ct);
            if (attempt.AfterCommit is not null)
                await attempt.AfterCommit(CancellationToken.None);   // SAU commit: không gắn với yêu cầu (đóng tab không làm mất EV-10 — R-11-02-45)
            if (attempt.Response is not null)
                return attempt.Response;

            var state = await _guard.RejectStateAsync<NightAuditCommandResultDTO>(requestId, attempt.ReasonCode, attempt.StateMessage, ct);
            if (!state.Status && state.Data is not null)
                state.Data.MissingReasonCodes = [.. attempt.MissingReasonCodes];
            return state;
        }
        catch (Exception ex) when (IsBusy(ex))
        {
            _logger.LogWarning(ex, "Đóng ngày: chờ khoá quá hạn hoặc bị chọn làm nạn nhân bế tắc");
            await PublishCloseFailedAsync(hotelId, model.ExpectedDate, NightAuditRules.FailureLockTimeout);
            return Reject(NightAuditRules.CodeErrBusy, NightAuditRules.MsgErrBusy);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai lệnh cùng RequestId chạy song song: bên thắng đã lưu OK ⇒ bên thua trả kết quả đã lưu (CommandRequestGuard mục 6a).
            var replay = await _guard.ReplayAsync<NightAuditCommandResultDTO>(requestId, NightAuditRules.MsgDataChanged, null, CancellationToken.None);
            if (replay is not null)
                return replay;
            _logger.LogError(ex, "Đóng ngày: lỗi ghi");
            await PublishCloseFailedAsync(hotelId, model.ExpectedDate, NightAuditRules.FailureWrite);
            return Reject(NightAuditRules.CodeWriteFailed, NightAuditRules.MsgCloseFailed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Đóng ngày: không thành công");
            await PublishCloseFailedAsync(hotelId, model.ExpectedDate, ex is DbUpdateException ? NightAuditRules.FailureWrite : NightAuditRules.FailureOther);
            return Reject(NightAuditRules.CodeWriteFailed, NightAuditRules.MsgCloseFailed);
        }
    }

    /// <summary>[Rule] R-11-02-30, 31: kiểm đầu vào (từ chối cả lệnh, KHÔNG lưu theo <c>RequestId</c>); trả lý do đã cắt theo mã kiểm.</summary>
    private static APIResponse<NightAuditCommandResultDTO>? ValidateClose(CloseDayCommand model, out Dictionary<string, string> reasons)
    {
        reasons = new Dictionary<string, string>(StringComparer.Ordinal);
        if (model.ExpectedDate is null)
            return Reject(NightAuditRules.CodeErrInput, NightAuditRules.MsgErrInput, nameof(model.ExpectedDate));
        if (NightAuditRules.Clean(model.Note) is { Length: > NightAuditRules.NoteMaxLength })
            return Reject(NightAuditRules.CodeNoteTooLong, NightAuditRules.MsgNoteTooLong, nameof(model.Note));

        foreach (var item in model.CheckReasons ?? [])
        {
            var code = NightAuditRules.Clean(item.CheckCode);
            if (code is null)
                continue;
            if (reasons.ContainsKey(code))
                return Reject(NightAuditRules.CodeCheckReasonInvalid, NightAuditRules.DuplicateReasonMessage(code), nameof(model.CheckReasons));
            var reason = NightAuditRules.Clean(item.Reason) ?? string.Empty;
            if (reason.Length > NightAuditRules.NoteMaxLength)
                return Reject(NightAuditRules.CodeCheckReasonInvalid, NightAuditRules.ReasonTooLongMessage(code), nameof(model.CheckReasons));
            reasons[code] = reason;
        }

        return null;
    }

    private async Task<NightAuditAttempt> RunCloseAsync(string requestId, DateTime expected, string? note, Dictionary<string, string> reasons, Hotel hotel, NightAuditGateLimits limits, CancellationToken ct)
    {
        // Khoá 1 (R-11-02-34): ĐỘC QUYỀN TimeSystem TRƯỚC mọi kiểm; khoá 2 (R-11-02-36): CHIA SẺ Room của khách sạn tới hết TX-08.
        if (!await _rowLock.LockSystemTimeExclusiveAsync(limits.Total, ct))
            return NightAuditAttempt.Done(Reject(NightAuditRules.CodeNoSystemDate, NightAuditRules.MsgNoSystemDate));
        await _rowLock.LockHotelRoomsSharedAsync(limits.Total, ct);

        var row = await _timeSystems.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: false, cancellationToken: ct);
        if (row is null)
            return NightAuditAttempt.Done(Reject(NightAuditRules.CodeNoSystemDate, NightAuditRules.MsgNoSystemDate));
        var day = row.Date.Date;
        if (day != expected)
        {
            var changed = Reject(NightAuditRules.CodeErrDay, NightAuditRules.DayChangedMessage(expected, day));
            changed.Data.BusinessDate = day;
            return NightAuditAttempt.Done(changed);   // R-11-02-37: không ghi, không lưu theo RequestId, không EV-23
        }

        // R-11-02-38: chạy lại GATE-05 DƯỚI khoá, dừng ở vướng Chặn đầu tiên; giờ C đọc SAU khi lấy khoá (R-11-02-17).
        var now = Clock();
        var context = await BuildContextAsync(NightAuditGate.Close, NightAuditCheckMode.Commit, day, now, hotel, ct);
        var run = await _runner.RunAsync(context, limits, stopAtFirstBlock: true, ct);
        if (run.HasBlock)
            return NightAuditAttempt.Block(run.CountOf(NightAuditIssueLevel.Block), day);

        // R-11-02-28, 39: MỘT lý do 10–500 ký tự cho MỖI mã kiểm có vướng mức R; lý do của mã khác bị bỏ qua (R-11-02-31).
        var required = run.ReasonCheckCodes;
        var missing = required.Where(code => !reasons.TryGetValue(code, out var reason) || !NightAuditRules.IsValidCheckReason(reason)).ToList();
        if (missing.Count > 0)
            return NightAuditAttempt.State(NightAuditRules.ReasonMissingCheckReasons, NightAuditRules.MissingReasonMessage(missing), missing);
        var effective = required.ToDictionary(code => code, code => reasons[code], StringComparer.Ordinal);

        // R-11-02-40…44: ghi trong CÙNG TX-08.
        var me = _currentUser.UserId;
        var nextDay = day.AddDays(1);
        row.Date = nextDay;
        var seal = run.Seal;
        var summary = NightAuditSummary.Build(run, effective);
        var log = new NightAuditLog
        {
            Date = day, Action = ENightAuditAction.Close, UserId = me, CreatedDate = now, Note = note,
            CheckCount = run.CheckCount,
            WarningCount = run.CountOf(NightAuditIssueLevel.HighWarning) + run.CountOf(NightAuditIssueLevel.ReasonWarning) + run.CountOf(NightAuditIssueLevel.Warning),
            CheckSummary = summary, CheckDurationMs = (int)Math.Min(run.DurationMs, int.MaxValue),
            SealTransactionCount = seal?.TransactionCount, SealRevenue = seal?.Revenue, SealPayment = seal?.Payment, SealCash = seal?.Cash,
        };
        await _logs.AddAsync(log, ct);   // HotelId do repository có phạm vi đóng dấu (H1)
        await _logs.SaveChangesAsync(ct);   // lưu kèm TimeSystem.Date (cùng DbContext, cùng giao dịch)

        foreach (var (roomTypeId, available) in await AvailabilityAsync(day, ct))
            await _availability.AddAsync(new NightAuditAvailability { NightAuditLogId = log.Id, RoomTypeId = roomTypeId, AvailableRooms = available }, ct);
        await _availability.SaveChangesAsync(ct);

        // R-11-02-48: nhật ký lõi CloseDay + đổi giá trị TimeSystem.Date + lý do đầy đủ từng mã kiểm, cùng TX-08 (lỗi ⇒ rollback).
        var lines = new List<string>
        {
            $"CloseDay: đóng ngày {NightAuditRules.Day(day)}, ngày hệ thống chuyển sang {NightAuditRules.Day(nextDay)}",
            $"TimeSystem.Date: {NightAuditRules.Day(day)} → {NightAuditRules.Day(nextDay)}",
        };
        lines.AddRange(effective.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"Lý do {x.Key}: {ChangeLogText.Quote(x.Value)}"));
        if (note is not null)
            lines.Add($"Ghi chú: → {ChangeLogText.Quote(note)}");
        await WriteCoreLogAsync(log, lines);

        // R-11-02-45 + A-123(1): EV-10 phát SAU KHI TX-08 commit (bộ phát H3 gọi bên nhận đồng bộ — bên nhận lỗi KHÔNG được rollback Đóng ngày); chống trùng / thử lại chờ outbox A-55.
        var closedEvent = new NightAuditClosedEvent(hotel.Id, log.Id, day, log.WarningCount ?? 0, NightAuditSummary.HighWarningCount(summary), now, me);

        var result = new NightAuditCommandResultDTO { ResultCode = CommandRequestGuard.CodeOk, LogId = log.Id, ActionDate = day, BusinessDate = nextDay };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return NightAuditAttempt.Committed(APIResponseWith<NightAuditCommandResultDTO>.StatusOk(result, NightAuditRules.ClosedMessage(day)), _ => PublishAfterCommitAsync(closedEvent));
    }

    /// <summary>[Rule] R-11-02-38: sau rollback, chạy lại xem trước KHÔNG khoá để trả đủ danh sách; KHÔNG lưu theo <c>RequestId</c>, KHÔNG EV-23 (R-11-02-47).</summary>
    private async Task<APIResponse<NightAuditCommandResultDTO>> BlockedCloseAsync(NightAuditAttempt attempt, CancellationToken ct)
    {
        var preview = await RunClosePreviewAsync(new NightAuditIssueQuery(), ct);
        var blocks = Math.Max(preview.BlockCount, attempt.BlockCount);
        var response = Reject(NightAuditRules.CodeGateBlocked, NightAuditRules.CloseBlockedMessage(attempt.BusinessDate, blocks));
        response.Data.BlockCount = blocks;
        response.Data.Preview = preview;
        return response;
    }

    /// <summary>
    /// [Rule] R-11-02-41: mỗi loại phòng có ít nhất một phòng thuộc khu vực cho thuê phòng (<c>Zone.Type</c> 0) một dòng; số khả dụng = phòng đang sử dụng (<c>Room.Status</c>), thuộc khu vực đó, KHÔNG có khoá hiệu lực tại ngày
    /// vừa đóng theo định nghĩa của MOD-02 (<see cref="RoomBlockRules"/> — MOD-11 không tự suy hiệu lực); bằng 0 vẫn ghi.
    /// </summary>
    private async Task<List<(int RoomTypeId, int Available)>> AvailabilityAsync(DateTime day, CancellationToken ct)
    {
        var zoneIds = await _zones.SearchAsync(predicate: x => x.Type == EZoneType.Hotel, select: x => x.Id, cancellationToken: ct);
        if (zoneIds.Count == 0)
            return [];
        var rooms = await _rooms.SearchAsync(predicate: x => zoneIds.Contains(x.ZoneId), select: x => new { x.Id, x.RoomTypeId, x.Status }, cancellationToken: ct);
        var roomIds = rooms.Select(x => x.Id).ToList();
        var blocks = await _blocks.SearchAsync(predicate: x => roomIds.Contains(x.RoomId) && x.StartDate < day.AddDays(1), select: x => new { x.RoomId, x.StartDate, x.PlannedEndDate, x.ActualEndDate }, cancellationToken: ct);
        var blocked = blocks
            .Where(b => RoomBlockRules.EffectiveFrom(b.StartDate) <= day && (RoomBlockRules.EffectiveTo(b.PlannedEndDate, b.ActualEndDate, day) is not { } to || day < to))
            .Select(b => b.RoomId)
            .ToHashSet();
        return rooms.GroupBy(x => x.RoomTypeId)
            .OrderBy(g => g.Key)
            .Select(g => (g.Key, g.Count(r => r.Status && !blocked.Contains(r.Id))))
            .ToList();
    }
}

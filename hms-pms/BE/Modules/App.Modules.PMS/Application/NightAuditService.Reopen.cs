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

/// <summary>Phần MỞ LẠI NGÀY (K24 <c>ReopenDay</c>; F-11-03 R-11-03-9, 20…31; TX-08) của <see cref="NightAuditService"/>.</summary>
public sealed partial class NightAuditService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự R-11-03-21…23: <c>RequestId</c> → tra <c>CommandRequest</c> → đầu vào → TX-08 { khoá độc quyền <c>TimeSystem</c> → ERR-DAY → <c>ExpectedLogId</c> ≠ dòng mới nhất ⇒ ERR-STATE (lưu)
    /// → GATE-06 dưới khoá (giờ đọc sau khoá, R-11-03-7) → lùi một ngày + dòng Reopen + nhật ký lõi + lưu OK } → EV-11 SAU commit (A-123(1)). Lỗi ⇒ rollback, KHÔNG EV-23 (R-11-03-28).
    /// </remarks>
    public async Task<APIResponse<NightAuditCommandResultDTO>> ReopenDay(ReopenDayCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            if (requestId.Length == 0)
                return Reject(NightAuditRules.CodeRequestIdInvalid, NightAuditRules.MsgRequestIdInvalid, nameof(model.RequestId));
            if (CommandRequestGuard.ValidateRequestId<NightAuditCommandResultDTO>(requestId) is { } shape)
                return shape;

            var replay = await _guard.ReplayAsync<NightAuditCommandResultDTO>(requestId, NightAuditRules.MsgDataChanged, null, ct);
            if (replay is not null)
                return replay;

            if (ValidateReopen(model) is { } invalid)
                return invalid;

            var hotel = await RequireHotelAsync(ct);
            var limits = Limits(hotel);
            var reason = NightAuditRules.Clean(model.Note)!;
            var attempt = await _transaction.ExecuteInTransactionAsync(
                () => RunReopenAsync(requestId, model.ExpectedDate!.Value.Date, model.ExpectedLogId!.Value, reason, hotel, limits, ct), IsolationLevel.ReadCommitted, ct);
            if (attempt.Blocked)
            {
                var preview = await RunReopenPreviewAsync(new NightAuditIssueQuery(), ct);
                // A-134 / review đợt 3: số vướng = mức Chặn; câu của xem trước CHỈ khi xem trước cũng thấy chặn (giữa hai lượt dữ liệu có thể đổi ⇒ câu «Có thể mở lại…» không được trả kèm GATE_BLOCKED).
                var blocks = Math.Max(preview.BlockCount, attempt.BlockCount);
                var message = !preview.CanReopen && preview.Message is { Length: > 0 } seen ? seen : NightAuditRules.ReopenBlockedMessage(attempt.BusinessDate, blocks);
                var response = Reject(NightAuditRules.CodeGateBlocked, message);
                response.Data.BlockCount = blocks;
                response.Data.ReopenPreview = preview;
                return response;
            }

            if (attempt.AfterCommit is not null)
                await attempt.AfterCommit(CancellationToken.None);   // SAU commit: không gắn với yêu cầu (đóng tab không làm mất EV-11 — R-11-03-25)
            if (attempt.Response is not null)
                return attempt.Response;
            return await _guard.RejectStateAsync<NightAuditCommandResultDTO>(requestId, attempt.ReasonCode, attempt.StateMessage, ct);
        }
        catch (Exception ex) when (IsBusy(ex))
        {
            _logger.LogWarning(ex, "Mở lại ngày: chờ khoá quá hạn hoặc bị chọn làm nạn nhân bế tắc");
            return Reject(NightAuditRules.CodeErrBusy, NightAuditRules.MsgErrBusy);   // R-11-03-20: KHÔNG EV-23
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            var replay = await _guard.ReplayAsync<NightAuditCommandResultDTO>(requestId, NightAuditRules.MsgDataChanged, null, CancellationToken.None);
            if (replay is not null)
                return replay;
            _logger.LogError(ex, "Mở lại ngày: lỗi ghi");
            return Reject(NightAuditRules.CodeWriteFailed, NightAuditRules.MsgReopenFailed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Mở lại ngày: không thành công");
            return Reject(NightAuditRules.CodeWriteFailed, NightAuditRules.MsgReopenFailed);
        }
    }

    /// <summary>[Rule] R-11-03-23: kiểm đầu vào (từ chối cả lệnh, KHÔNG lưu theo <c>RequestId</c>).</summary>
    private static APIResponse<NightAuditCommandResultDTO>? ValidateReopen(ReopenDayCommand model)
    {
        if (model.ExpectedDate is null)
            return Reject(NightAuditRules.CodeErrInput, NightAuditRules.MsgErrInput, nameof(model.ExpectedDate));
        if (model.ExpectedLogId is not > 0)
            return Reject(NightAuditRules.CodeExpectedLogInvalid, NightAuditRules.MsgExpectedLogInvalid, nameof(model.ExpectedLogId));
        var note = NightAuditRules.Clean(model.Note);
        if (note is null)
            return Reject(NightAuditRules.CodeReasonRequired, NightAuditRules.MsgReasonRequired, nameof(model.Note));
        if (note.Length > NightAuditRules.NoteMaxLength)
            return Reject(NightAuditRules.CodeNoteTooLong, NightAuditRules.MsgNoteTooLong, nameof(model.Note));
        return null;
    }

    private async Task<NightAuditAttempt> RunReopenAsync(string requestId, DateTime expected, int expectedLogId, string reason, Hotel hotel, NightAuditGateLimits limits, CancellationToken ct)
    {
        // R-11-03-20: khoá ĐỘC QUYỀN TimeSystem TRƯỚC mọi kiểm.
        if (!await _rowLock.LockSystemTimeExclusiveAsync(limits.Total, ct))
            return NightAuditAttempt.Done(Reject(NightAuditRules.CodeNoSystemDate, NightAuditRules.MsgNoSystemDate));

        var row = await _timeSystems.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: false, cancellationToken: ct);
        if (row is null)
            return NightAuditAttempt.Done(Reject(NightAuditRules.CodeNoSystemDate, NightAuditRules.MsgNoSystemDate));
        var day = row.Date.Date;
        if (day != expected)
        {
            var changed = Reject(NightAuditRules.CodeErrDay, NightAuditRules.DayChangedMessage(expected, day));
            changed.Data.BusinessDate = day;
            return NightAuditAttempt.Done(changed);
        }

        // R-11-03-21: dòng mới nhất khác ExpectedLogId ⇒ ERR-STATE (lưu theo RequestId).
        var now = Clock();
        var context = await BuildContextAsync(NightAuditGate.Reopen, NightAuditCheckMode.Commit, day, now, hotel, ct);
        if (context.LatestLog?.Id != expectedLogId)
            return NightAuditAttempt.State(NightAuditRules.ReasonLatestLogChanged, NightAuditRules.MsgDataChanged);

        // R-11-03-5 / R-11-04-22: dòng Close mới nhất PHẢI là ngày hệ thống − 1 (nhật ký và ngày hệ thống khớp); lệch ⇒ ERR-STATE (lưu), KHÔNG lùi ngày.
        if (context.LatestLog is { Action: ENightAuditAction.Close } latestClose && latestClose.Date.Date != day.AddDays(-1))
            return NightAuditAttempt.State(NightAuditRules.ReasonLogDateMismatch, NightAuditRules.LogDateMismatchMessage(latestClose.Date, day));

        var run = await _runner.RunAsync(context, limits, stopAtFirstBlock: true, ct);
        if (run.HasBlock)
            return NightAuditAttempt.Block(run.CountOf(NightAuditIssueLevel.Block), context.LatestLog.Date.Date);

        // R-11-03-24: lùi đúng MỘT ngày; dòng Reopen mang ngày được mở lại (OQ-M11-002), lý do; tám cột kiểm / niêm phong trống.
        var me = _currentUser.UserId;
        var reopened = day.AddDays(-1);
        row.Date = reopened;
        var log = new NightAuditLog { Date = reopened, Action = ENightAuditAction.Reopen, UserId = me, CreatedDate = now, Note = reason };
        await _logs.AddAsync(log, ct);
        await _logs.SaveChangesAsync(ct);

        await WriteCoreLogAsync(log,
        [
            $"ReopenDay: mở lại ngày {NightAuditRules.Day(reopened)}, lý do {ChangeLogText.Quote(reason)}",
            $"TimeSystem.Date: {NightAuditRules.Day(day)} → {NightAuditRules.Day(reopened)}",
        ]);

        // R-11-03-25 + A-123(1): EV-11 phát SAU KHI TX-08 commit; bên nhận lỗi không rollback Mở lại ngày.
        var reopenedEvent = new NightAuditReopenedEvent(hotel.Id, log.Id, reopened, now, me);

        var result = new NightAuditCommandResultDTO { ResultCode = CommandRequestGuard.CodeOk, LogId = log.Id, ActionDate = reopened, BusinessDate = reopened };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return NightAuditAttempt.Committed(APIResponseWith<NightAuditCommandResultDTO>.StatusOk(result, NightAuditRules.ReopenedMessage(reopened)), _ => PublishAfterCommitAsync(reopenedEvent));
    }
}

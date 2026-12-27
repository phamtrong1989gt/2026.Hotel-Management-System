using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần SỬA NGÀY HỆ THỐNG (K25 <c>SetSystemDate</c>; F-11-05; TX-18; đợt 3 A-135) của <see cref="NightAuditService"/>: xem trước GATE-06 với <c>FromDate</c> = min(N, D) (không khoá, không ghi), lệnh SetDate
/// (khoá độc quyền <c>TimeSystem</c> như Đóng / Mở lại ngày, <c>RequestId</c>, một dòng <c>NightAuditLog</c> SetDate, nhật ký lõi A-67; KHÔNG sự kiện, KHÔNG <c>NightAuditAvailability</c>).
/// Dùng lại bản lưu tạm + phân trang của phần xem trước (cổng <see cref="NightAuditGate.Reopen"/>, khoá theo mã lượt — không đụng tệp <c>NightAuditService.Preview.cs</c>).
/// </summary>
public sealed partial class NightAuditService
{
    /// <inheritdoc />
    public async Task<APIResponse<NightAuditSetDatePreviewDTO>> PreviewSetDate(NightAuditSetDateQuery query, CancellationToken ct = default)
    {
        try
        {
            return APIResponseWith<NightAuditSetDatePreviewDTO>.StatusOk(await RunSetDatePreviewAsync(query, ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<NightAuditSetDatePreviewDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditIssuePageDTO>> SetDateIssues(NightAuditSetDateQuery query, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var snapshot = await _previews.GetAsync(NightAuditGate.Reopen, _currentUser.UserId, hotel.Id, query.PreviewRunId, ct);
            if (snapshot is not null)
                return APIResponseWith<NightAuditIssuePageDTO>.StatusOk(Page(snapshot, query, restarted: false));

            // [Rule] Bản tạm hết hạn / không có ⇒ chạy lại xem trước với N của truy vấn, KHÔNG báo lỗi (cùng luật R-11-02-7).
            var preview = await RunSetDatePreviewAsync(query, ct);
            return APIResponseWith<NightAuditIssuePageDTO>.StatusOk(new NightAuditIssuePageDTO { PreviewRunId = preview.PreviewRunId, Restarted = true, Items = preview.Issues, Total = preview.IssueTotal });
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<NightAuditIssuePageDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự R-11-05-19…23: <c>RequestId</c> → tra <c>CommandRequest</c> TRƯỚC mọi so sánh → đầu vào (R-11-05-22) → TX-18 { khoá độc quyền <c>TimeSystem</c> (CF-31 ⇒ ERR-BUSY) → ERR-DAY →
    /// <c>ExpectedLogId</c> ≠ dòng mới nhất ⇒ ERR-STATE (lưu) → ba điều kiện của N dưới khoá (R-11-05-9) → GATE-06 (FromDate = min(N, D), giờ đọc sau khoá) → Date = N + dòng SetDate + nhật ký lõi + lưu OK }.
    /// KHÔNG phát sự kiện (R-11-05-24); lỗi ⇒ rollback, WRITE_FAILED (R-11-05-26).
    /// </remarks>
    public async Task<APIResponse<NightAuditCommandResultDTO>> SetDate(SetDateCommand model, CancellationToken ct = default)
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

            if (ValidateSetDate(model) is { } invalid)
                return invalid;

            var hotel = await RequireHotelAsync(ct);
            var limits = Limits(hotel);
            var reason = NightAuditRules.Clean(model.Note)!;
            var newDate = model.NewDate!.Value.Date;
            var attempt = await _transaction.ExecuteInTransactionAsync(
                () => RunSetDateAsync(requestId, newDate, model.ExpectedDate!.Value.Date, model.ExpectedLogId, reason, hotel, limits, ct), IsolationLevel.ReadCommitted, ct);
            if (attempt.Blocked)
            {
                // R-11-05-11: chặn cứng, KHÔNG ghi; trả danh sách vướng bằng một lượt xem trước KHÔNG khoá (ngoài TX-18).
                var preview = await RunSetDatePreviewAsync(new NightAuditSetDateQuery { NewDate = newDate }, ct);
                var response = Reject(NightAuditRules.CodeGateBlocked, NightAuditSetDateRules.BlockedMessage(attempt.BusinessDate, newDate, Math.Max(preview.BlockCount, attempt.BlockCount)));
                response.Data.BlockCount = Math.Max(preview.BlockCount, attempt.BlockCount);
                response.Data.SetDatePreview = preview;
                return response;
            }

            if (attempt.Response is not null)
                return attempt.Response;
            return await _guard.RejectStateAsync<NightAuditCommandResultDTO>(requestId, attempt.ReasonCode, attempt.StateMessage, ct);
        }
        catch (Exception ex) when (IsBusy(ex))
        {
            _logger.LogWarning(ex, "Sửa ngày hệ thống: chờ khoá quá hạn hoặc bị chọn làm nạn nhân bế tắc");
            return Reject(NightAuditRules.CodeErrBusy, NightAuditRules.MsgErrBusy);   // R-11-05-21: không ghi, không lưu theo RequestId
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            var replay = await _guard.ReplayAsync<NightAuditCommandResultDTO>(requestId, NightAuditRules.MsgDataChanged, null, CancellationToken.None);
            if (replay is not null)
                return replay;
            _logger.LogError(ex, "Sửa ngày hệ thống: lỗi ghi");
            return Reject(NightAuditRules.CodeWriteFailed, NightAuditSetDateRules.MsgSetDateFailed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Sửa ngày hệ thống: không thành công");
            return Reject(NightAuditRules.CodeWriteFailed, NightAuditSetDateRules.MsgSetDateFailed);
        }
    }

    /// <summary>[Rule] R-11-05-22: kiểm đầu vào (từ chối cả lệnh, KHÔNG lưu theo <c>RequestId</c>); <c>ExpectedLogId</c> trống HỢP LỆ (R-11-05-19), có mà ≤ 0 ⇒ EXPECTED_LOG_INVALID.</summary>
    private static APIResponse<NightAuditCommandResultDTO>? ValidateSetDate(SetDateCommand model)
    {
        if (model.ExpectedDate is null)
            return Reject(NightAuditRules.CodeErrInput, NightAuditRules.MsgErrInput, nameof(model.ExpectedDate));
        if (model.NewDate is null)
            return Reject(NightAuditSetDateRules.CodeNewDateInvalid, NightAuditSetDateRules.MsgNewDateInvalid, nameof(model.NewDate));
        if (model.ExpectedLogId is <= 0)
            return Reject(NightAuditRules.CodeExpectedLogInvalid, NightAuditRules.MsgExpectedLogInvalid, nameof(model.ExpectedLogId));
        var note = NightAuditRules.Clean(model.Note);
        if (note is null)
            return Reject(NightAuditRules.CodeReasonRequired, NightAuditSetDateRules.MsgReasonRequired, nameof(model.Note));
        if (note.Length > NightAuditRules.NoteMaxLength)
            return Reject(NightAuditRules.CodeNoteTooLong, NightAuditRules.MsgNoteTooLong, nameof(model.Note));
        return null;
    }

    private async Task<NightAuditAttempt> RunSetDateAsync(string requestId, DateTime newDate, DateTime expected, int? expectedLogId, string reason, Hotel hotel, NightAuditGateLimits limits, CancellationToken ct)
    {
        // R-11-05-21: khoá ĐỘC QUYỀN TimeSystem TRƯỚC mọi so sánh trạng thái.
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

        // R-11-05-19: dòng mới nhất khác ExpectedLogId (kể cả «trống» khi đã có dòng) ⇒ ERR-STATE (lưu theo RequestId).
        var now = Clock();
        var from = NightAuditSetDateRules.FromDate(newDate, day);
        var context = await BuildContextAsync(NightAuditGate.Reopen, NightAuditCheckMode.Commit, from, now, hotel, ct, ENightAuditAction.SetDate, newDate);
        if (context.LatestLog?.Id != expectedLogId)
            return NightAuditAttempt.State(NightAuditRules.ReasonLatestLogChanged, NightAuditRules.MsgDataChanged);

        // R-11-05-9: ba điều kiện của N kiểm lại dưới khoá (giờ đọc SAU khoá); vi phạm ⇒ chặn, không ghi, không lưu.
        var lastClosed = await LastClosedDateAsync(ct);
        if (NightAuditSetDateRules.CheckNewDate(newDate, day, now.Date, lastClosed) is { } violation)
            return NightAuditAttempt.Done(Reject(violation.Code, violation.Message, nameof(SetDateCommand.NewDate)));

        // R-11-05-10, 11: GATE-06 với FromDate = min(N, D); vướng Chặn ⇒ chặn cứng (dừng ở Chặn đầu như TX-08).
        var run = await _runner.RunAsync(context, limits, stopAtFirstBlock: true, ct);
        if (run.HasBlock)
            return NightAuditAttempt.Block(run.CountOf(NightAuditIssueLevel.Block), day);

        // R-11-05-23: Date = N; MỘT dòng SetDate (Date = N, PreviousDate = D, lý do; tám cột kiểm / niêm phong trống); nhật ký lõi cùng giao dịch (R-11-05-25).
        var me = _currentUser.UserId;
        row.Date = newDate;
        var log = new NightAuditLog { Date = newDate, Action = ENightAuditAction.SetDate, UserId = me, CreatedDate = now, Note = reason, PreviousDate = day };
        await _logs.AddAsync(log, ct);
        await _logs.SaveChangesAsync(ct);

        await WriteCoreLogAsync(log,
        [
            $"SetSystemDate: sửa ngày hệ thống từ {NightAuditRules.Day(day)} sang {NightAuditRules.Day(newDate)}, lý do {ChangeLogText.Quote(reason)}",
            $"TimeSystem.Date: {NightAuditRules.Day(day)} → {NightAuditRules.Day(newDate)}",
        ]);

        // R-11-05-24: KHÔNG NightAuditAvailability, KHÔNG EV-10 / EV-11 / EV-23 — module khác đọc ngày mới qua VW-01.
        var result = new NightAuditCommandResultDTO { ResultCode = CommandRequestGuard.CodeOk, LogId = log.Id, ActionDate = newDate, BusinessDate = newDate };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return NightAuditAttempt.Done(APIResponseWith<NightAuditCommandResultDTO>.StatusOk(result, NightAuditSetDateRules.DoneMessage(day, newDate)));
    }

    /// <summary>[Rule] R-11-05-1…11, 17: phần đầu (D, C, L, C + 1, ExpectedLogId) → ba điều kiện của N → GATE-06 xem trước KHÔNG khoá (không dừng ở vướng đầu) + bản lưu tạm.</summary>
    private async Task<NightAuditSetDatePreviewDTO> RunSetDatePreviewAsync(NightAuditSetDateQuery query, CancellationToken ct)
    {
        var hotel = await RequireHotelAsync(ct);
        var now = Clock();
        var dto = new NightAuditSetDatePreviewDTO { HotelId = hotel.Id, HotelCode = hotel.Code, HotelName = hotel.Name, ClockDate = now.Date, MaxDate = now.Date.AddDays(1) };
        var date = await _timeSystems.GetBusinessDateAsync(ct);
        if (date is null)
        {
            dto.Message = NightAuditRules.MsgNoSystemDate;   // R-11-05-4: khoá Sửa ngày hệ thống
            return dto;
        }

        var day = date.Value.Date;
        var latest = await _logs.GetLatestAsync(ct);
        dto.HasBusinessDate = true;
        dto.BusinessDate = day;
        dto.ExpectedLogId = latest?.Id;
        dto.LastClosedDate = await LastClosedDateAsync(ct);
        if (query.NewDate is not { } picked)
        {
            dto.Message = NightAuditSetDateRules.MsgPickNewDate;
            return dto;
        }

        var newDate = picked.Date;
        dto.NewDate = newDate;
        if (NightAuditSetDateRules.CheckNewDate(newDate, day, now.Date, dto.LastClosedDate) is { } violation)
        {
            dto.DateErrorCode = violation.Code;
            dto.DateErrorMessage = violation.Message;
            dto.Message = violation.Message;   // R-11-05-2 (luồng xem): vi phạm ⇒ khoá nút, KHÔNG chạy cổng
            return dto;
        }

        var from = NightAuditSetDateRules.FromDate(newDate, day);
        var context = await BuildContextAsync(NightAuditGate.Reopen, NightAuditCheckMode.Preview, from, now, hotel, ct, ENightAuditAction.SetDate, newDate);
        var run = await _runner.RunAsync(context, Limits(hotel), stopAtFirstBlock: false, ct);
        var snapshot = await SaveSnapshotAsync(NightAuditGate.Reopen, hotel.Id, run, ct);
        var page = Page(snapshot, query, restarted: false);
        var block = run.CountOf(NightAuditIssueLevel.Block);
        dto.PreviewRunId = snapshot.RunId;
        dto.FromDate = from;
        dto.CheckCount = run.CheckCount;
        dto.TotalIssueCount = run.TotalIssues;
        dto.BlockCount = block;
        dto.DurationMs = run.DurationMs;
        dto.CanSetDate = !run.HasBlock;   // cùng luật lệnh thật (chặn khi HasBlock — A-134)
        dto.Checks = Rows(run);
        dto.Issues = page.Items;
        dto.IssueTotal = page.Total;
        dto.Message = run.HasBlock ? NightAuditSetDateRules.BlockedMessage(day, newDate, block) : NightAuditSetDateRules.ReadyMessage(day, newDate);
        return dto;
    }

    /// <summary>[Rule] R-11-05-7: L = <c>Date</c> của dòng Close có <c>Id</c> lớn nhất (kể cả khi sau đó đã có Reopen hoặc SetDate); null khi chưa có dòng Close.</summary>
    private async Task<DateTime?> LastClosedDateAsync(CancellationToken ct)
    {
        var rows = await _logs.SearchTopAsync(1, x => x.Action == ENightAuditAction.Close, q => q.OrderByDescending(x => x.Id), cancellationToken: ct);
        return rows.Count == 0 ? null : rows[0].Date.Date;
    }
}

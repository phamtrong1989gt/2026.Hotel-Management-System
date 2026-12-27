using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-02-6…15: chỉ chủ ca, ca Open; không còn khoản chi chờ xác nhận; CF-20 chặn khi <c>FirstCountedCash</c> đã có và <c>RecountCount</c> ≥ N (trừ lượt miễn của <c>RejectedCloseRequestId</c>, R-10-02-14).
    /// Lần đầu ghi <c>FirstCountedCash</c> + <c>FirstCountedAt</c>, các lần sau tăng <c>RecountCount</c>; luôn ghi <c>LastViewedCountedCash</c>; KHÔNG ghi <c>CountedCash</c>. Kết quả lưu theo RequestId (gửi lại không tăng đếm lại).
    /// [Side-effect] UPDATE Shift (dấu đếm), nhật ký thao tác kèm số đã nhập, CommandRequest.
    /// </remarks>
    public Task<APIResponse<ShiftDifferenceResultDTO>> ViewDifference(ShiftViewDifferenceCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftDifferenceResultDTO>(model.RequestId,
            () => ShiftRules.IsWholeMoney(model.CountedCash) ? null : RejectField<ShiftDifferenceResultDTO>(nameof(model.CountedCash), ShiftRules.MsgCountedCashInvalid),
            (requestId, timeout) => RunViewDifferenceAsync(requestId, model, timeout, ct), ct);

    private async Task<ShiftAttempt<ShiftDifferenceResultDTO>> RunViewDifferenceAsync(string requestId, ShiftViewDifferenceCommand model, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var probe = await FindMyUnclosedAsync(ct);
        if (probe is null)
            return ShiftAttempt<ShiftDifferenceResultDTO>.Done(Reject<ShiftDifferenceResultDTO>(ShiftRules.CodeNoOpenShift, ShiftRules.MsgNoOpenShift));

        var shift = await LockAndLoadAsync(probe.Id, timeout, ct);
        if (shift is null || shift.Status != EShiftStatus.Open)
            return ShiftAttempt<ShiftDifferenceResultDTO>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgStateFallback);

        var pending = await PendingPayoutCountAsync(shift.Id, ct);
        if (pending > 0)
            return ShiftAttempt<ShiftDifferenceResultDTO>.Done(Reject<ShiftDifferenceResultDTO>(ShiftRules.CodePendingPayout, ShiftRules.PendingPayoutMessage(pending)));

        var counted = model.CountedCash!.Value;
        var exempt = await TryConsumeExemptionAsync(model.RejectedCloseRequestId, shift, counted, ct);
        var setting = await GetSettingRowAsync(false, ct);
        var first = shift.FirstCountedCash is null;
        if (!first && !exempt && setting?.MaxRecountCount is { } limit && shift.RecountCount >= limit)
            return ShiftAttempt<ShiftDifferenceResultDTO>.Done(Reject<ShiftDifferenceResultDTO>(ShiftRules.CodeRecountLimit, ShiftRules.RecountLimitMessage(limit)));

        var cash = await ComputeCashAsync(shift, ct);
        var now = AppClock.Now;
        if (first)
        {
            shift.FirstCountedCash = counted;
            shift.FirstCountedAt = now;
            shift.FirstCountedBusinessDate = (await _timeSystem.GetAsync(ct))?.Date;
        }
        else if (!exempt)
        {
            shift.RecountCount++;
        }

        shift.LastViewedCountedCash = counted;
        _shifts.Update(shift);
        await _shifts.SaveChangesAsync(ct);
        await WriteLogAsync(shift, $"ViewDifference: xem chênh lệch ca {shift.Id}, số đã nhập {ShiftRules.FormatMoney(counted)}", []);

        var result = ToDifference(shift, cash, counted);
        result.DifferenceThreshold = setting?.DifferenceThreshold;   // D3: chỉ lộ SAU khi đã gửi số đếm; lưu cùng kết quả nên gửi lại trả đúng như cũ
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return ShiftAttempt<ShiftDifferenceResultDTO>.Done(APIResponseWith<ShiftDifferenceResultDTO>.StatusOk(result));
    }

    /// <summary>Lượt miễn đếm lại (R-10-02-14): CHỈ khi lệnh Đóng ca bị từ chối cùng ca, kết quả đã lưu là ERR-STATE mã <c>EXPECTED_CASH_DOI</c>, số đếm trùng và cờ <c>IsUsed</c> còn tắt; dùng xong bật cờ.</summary>
    private async Task<bool> TryConsumeExemptionAsync(string? rejectedRequestId, Shift shift, decimal counted, CancellationToken ct)
    {
        var id = CommandRequestGuard.Normalize(rejectedRequestId);
        if (id.Length == 0)
            return false;
        var stored = await _commandRequests.FirstOrDefaultAsync(x => x.RequestId == id, asNoTracking: false, cancellationToken: ct);
        if (stored is not { ResultCode: CommandRequest.ResultErrState, IsUsed: false } || stored.ReasonCode != ShiftRules.ReasonExpectedCashChanged)
            return false;
        if (!TryReadRejected(stored.ResultJson, out var shiftId, out var rejectedCounted) || shiftId != shift.Id || rejectedCounted != counted)
            return false;
        stored.IsUsed = true;
        _commandRequests.Update(stored);
        return true;
    }

    private static bool TryReadRejected(string? json, out int shiftId, out decimal counted)
    {
        shiftId = 0;
        counted = 0;
        if (string.IsNullOrWhiteSpace(json))
            return false;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("ShiftId", out var s) || !doc.RootElement.TryGetProperty("CountedCash", out var c))
                return false;
            shiftId = s.GetInt32();
            counted = c.GetDecimal();
            return true;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }

    /// <summary>ERR-STATE do <c>ExpectedCash</c> đổi: lưu kèm <c>ShiftId</c> + <c>CountedCash</c> trong <c>ResultJson</c> (chưa có hai cột phụ ở bảng nền tảng — R-10-02-35, ghi ở DEVIATIONS) để lệnh Xem sau đó xin miễn đếm lại.</summary>
    private async Task<ShiftAttempt<TResult>> StateExpectedChangedAsync<TResult>(string requestId, int shiftId, decimal counted, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        var json = JsonSerializer.Serialize(new Dictionary<string, object> { ["Message"] = ShiftRules.MsgStateFallback, ["ShiftId"] = shiftId, ["CountedCash"] = counted });
        await _commandRequests.AddAsync(new CommandRequest { RequestId = requestId, ResultCode = CommandRequest.ResultErrState, ReasonCode = ShiftRules.ReasonExpectedCashChanged, ResultJson = json, IsUsed = false, CreatedDate = AppClock.Now }, ct);
        await _commandRequests.SaveChangesAsync(ct);
        return ShiftAttempt<TResult>.Done(CommandRequestGuard.ErrState<TResult>(ShiftRules.MsgStateFallback));
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-02-2 / 7 / 15 / 21…27: TX-14 (khoá chia sẻ TimeSystem → khoá độc quyền Shift); tính lại số kỳ vọng và so <c>ExpectedCashSeen</c> (khác ⇒ ERR-STATE <c>EXPECTED_CASH_DOI</c>), KHÔNG đòi lệnh Xem trước (dev 2026-12-11): chủ ca thấy phiếu ở <c>GetCloseSheet</c> rồi đóng thẳng.
    /// |chênh lệch| LỚN HƠN ngưỡng CF-05 ⇒ ghi <c>ShiftCloseRequest</c> Pending + ca → PendingClose (KHÔNG EV-14); ngược lại ca → Closed + <c>ThresholdAtClose</c> + EV-14. Cả hai nhánh ghi <c>FirstCountedCash</c> / <c>FirstCountedAt</c> nếu còn trống (yêu cầu bị từ chối / rút rồi đếm lại vẫn so được với lần đầu). [Side-effect] Một giao dịch; lõi từ chối nhật ký ⇒ lùi cả lượt.
    /// </remarks>
    public Task<APIResponse<ShiftSaveResultDTO>> Close(CloseShiftCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftSaveResultDTO>(model.RequestId, () => ValidateClose(model), (requestId, timeout) => RunCloseAsync(requestId, model, timeout, ct), ct);

    private static APIResponse<ShiftSaveResultDTO>? ValidateClose(CloseShiftCommand model)
    {
        if (!ShiftRules.IsWholeMoney(model.CountedCash))
            return RejectField<ShiftSaveResultDTO>(nameof(model.CountedCash), ShiftRules.MsgCountedCashInvalid);
        if (model.ExpectedCashSeen is null)
            return RejectField<ShiftSaveResultDTO>(nameof(model.ExpectedCashSeen), "Thiếu số tiền mặt phải có trong két, vui lòng tải lại rồi đóng ca.");
        if (ShiftRules.Clean(model.DifferenceReason) is { Length: > ShiftRules.TextMaxLength })
            return RejectField<ShiftSaveResultDTO>(nameof(model.DifferenceReason), ShiftRules.MsgReasonTooLong);
        if (ShiftRules.Clean(model.CloseNote) is { Length: > ShiftRules.TextMaxLength })
            return RejectField<ShiftSaveResultDTO>(nameof(model.CloseNote), ShiftRules.MsgOpenNoteTooLong);
        return null;
    }

    private async Task<ShiftAttempt<ShiftSaveResultDTO>> RunCloseAsync(string requestId, CloseShiftCommand model, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var probe = await FindMyUnclosedAsync(ct);
        if (probe is null)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeNoOpenShift, ShiftRules.MsgNoOpenShift));

        var shift = await LockAndLoadAsync(probe.Id, timeout, ct);
        if (shift is null || shift.Status != EShiftStatus.Open)
            return ShiftAttempt<ShiftSaveResultDTO>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgStateFallback);

        var pending = await PendingPayoutCountAsync(shift.Id, ct);
        if (pending > 0)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodePendingPayout, ShiftRules.PendingPayoutMessage(pending)));

        var counted = model.CountedCash!.Value;
        var cash = await ComputeCashAsync(shift, ct);
        if (cash.Expected != model.ExpectedCashSeen)
            return await StateExpectedChangedAsync<ShiftSaveResultDTO>(requestId, shift.Id, counted, ct);

        var difference = counted - cash.Expected;
        var reason = ShiftRules.Clean(model.DifferenceReason);
        if (difference != 0 && reason is null)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(RejectField<ShiftSaveResultDTO>(nameof(model.DifferenceReason), ShiftRules.DifferenceReasonMessage(difference)));

        var setting = await GetSettingRowAsync(false, ct);
        var threshold = setting?.DifferenceThreshold;
        var now = AppClock.Now;
        var businessDate = (await _timeSystem.GetAsync(ct))?.Date;   // ngày hệ thống để HIỂN THỊ (decisions #43 / #45); không so, không chặn
        var me = _currentUser.UserId;
        var closeNote = ShiftRules.Clean(model.CloseNote);
        ShiftSaveResultDTO result;
        var closedNow = false;
        if (ShiftRules.NeedsApproval(difference, threshold))
        {
            var request = new ShiftCloseRequest
            {
                ShiftId = shift.Id, Status = EShiftCloseRequestStatus.Pending, CountedCash = counted, ExpectedCash = cash.Expected, Difference = difference,
                DifferenceReason = reason!, CloseNote = closeNote, ThresholdAtRequest = threshold!.Value, CreatedDate = now, BusinessDate = businessDate, CreatedUser = me,
            };
            await _closeRequests.AddAsync(request, ct);
            shift.Status = EShiftStatus.PendingClose;
            if (shift.FirstCountedCash is null)
            {
                shift.FirstCountedCash = counted;
                shift.FirstCountedAt = now;
                shift.FirstCountedBusinessDate = businessDate;
            }

            _shifts.Update(shift);
            await _shifts.SaveChangesAsync(ct);
            await WriteLogAsync(shift, $"CloseShift: ca {shift.Id} vượt ngưỡng, gửi yêu cầu duyệt đóng ca", ["Trạng thái: Đang mở → Chờ duyệt đóng"]);
            result = new ShiftSaveResultDTO
            {
                ResultCode = CommandRequestGuard.CodeOk, ShiftId = shift.Id, Status = shift.Status, CloseRequestId = request.Id, NeedsApproval = true,
                Message = ShiftRules.NeedsApprovalMessage(difference, threshold.Value),
            };
        }
        else
        {
            ApplyClose(shift, cash, counted, EShiftCloseKind.Normal, me, null, reason, null, closeNote, threshold, now, businessDate);
            _shifts.Update(shift);
            await _shifts.SaveChangesAsync(ct);
            await WriteLogAsync(shift, $"CloseShift: đóng ca {shift.Id}, đếm {ShiftRules.FormatMoney(counted)}, chênh lệch {ShiftRules.FormatMoney(difference)}", ClosedFieldLines(shift, EShiftStatus.Open));
            result = ClosedResult(shift);
            closedNow = true;
        }

        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        if (closedNow)
            await PublishClosedAsync(shift, ct);   // EV-14 phát SAU nhật ký + lưu RequestId (bên nhận lỗi ⇒ lùi cả giao dịch, không để lại dấu vết nửa vời)
        return ShiftAttempt<ShiftSaveResultDTO>.Done(APIResponseWith<ShiftSaveResultDTO>.StatusOk(result));
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-02-29: chỉ chủ ca của ca PendingClose; lý do 1–500; yêu cầu còn Pending (đã duyệt / từ chối ⇒ ERR-STATE); yêu cầu → Withdrawn (<c>DecisionNote</c> = lý do), ca → Open nhận lại giao dịch tiền mặt. KHÔNG phát EV-14.
    /// [Side-effect] UPDATE Shift + ShiftCloseRequest, nhật ký kèm lý do, CommandRequest — một giao dịch.
    /// </remarks>
    public Task<APIResponse<ShiftSaveResultDTO>> WithdrawClose(WithdrawShiftCloseCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftSaveResultDTO>(model.RequestId, () => ValidateReason<ShiftSaveResultDTO>(model.WithdrawReason, nameof(model.WithdrawReason), ShiftRules.MsgWithdrawReasonRequired),
            (requestId, timeout) => RunWithdrawAsync(requestId, model, timeout, ct), ct);

    private static APIResponse<TResult>? ValidateReason<TResult>(string? text, string field, string requiredMessage) where TResult : class, ICommandRequestResult, new()
    {
        var clean = ShiftRules.Clean(text);
        if (clean is null)
            return RejectField<TResult>(field, requiredMessage);
        return clean.Length > ShiftRules.TextMaxLength ? RejectField<TResult>(field, ShiftRules.MsgReasonTooLong) : null;
    }

    private async Task<ShiftAttempt<ShiftSaveResultDTO>> RunWithdrawAsync(string requestId, WithdrawShiftCloseCommand model, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var probe = await FindMyUnclosedAsync(ct);
        if (probe is null)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeNoOpenShift, ShiftRules.MsgNoOpenShift));

        var shift = await LockAndLoadAsync(probe.Id, timeout, ct);
        if (shift is null || shift.Status != EShiftStatus.PendingClose)
            return ShiftAttempt<ShiftSaveResultDTO>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgStateFallback);

        var request = await _closeRequests.FirstOrDefaultAsync(x => x.ShiftId == shift.Id && x.Status == EShiftCloseRequestStatus.Pending, asNoTracking: false, cancellationToken: ct);
        if (request is null)
            return ShiftAttempt<ShiftSaveResultDTO>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgStateFallback);

        var now = AppClock.Now;
        var reason = ShiftRules.Clean(model.WithdrawReason)!;
        request.Status = EShiftCloseRequestStatus.Withdrawn;
        request.DecisionNote = reason;
        request.UpdatedDate = now;
        request.DecidedBusinessDate = (await _timeSystem.GetAsync(ct))?.Date;
        request.UpdatedUser = _currentUser.UserId;
        shift.Status = EShiftStatus.Open;
        _closeRequests.Update(request);
        _shifts.Update(shift);
        await _shifts.SaveChangesAsync(ct);
        await WriteLogAsync(shift, $"WithdrawClose: rút yêu cầu đóng ca {shift.Id}, lý do {ChangeLogText.Quote(reason)}", ["Trạng thái: Chờ duyệt đóng → Đang mở", "Yêu cầu đóng ca: Chờ duyệt → Đã rút"]);

        var result = new ShiftSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, ShiftId = shift.Id, Status = shift.Status, CloseRequestId = request.Id };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return ShiftAttempt<ShiftSaveResultDTO>.Done(APIResponseWith<ShiftSaveResultDTO>.StatusOk(result));
    }
}

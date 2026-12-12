using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-04-3…6 / 11 / 12 / 19: chỉ ca Open của người KHÁC (<c>OWN_SHIFT_BLOCKED</c> / <c>PENDING_CLOSE_BLOCKED</c> / ERR-STATE khi đã Closed); không còn khoản chi chờ xác nhận. CHỈ tính, trả sáu số và ghi nhật ký —
    /// KHÔNG ghi <c>FirstCountedCash</c> / <c>FirstCountedAt</c> / <c>LastViewedCountedCash</c> / <c>RecountCount</c> vào ca. [Side-effect] Nhật ký thao tác + CommandRequest (kết quả lưu theo RequestId).
    /// </remarks>
    public Task<APIResponse<ShiftDifferenceResultDTO>> ForceViewDifference(ShiftViewDifferenceCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftDifferenceResultDTO>(model.RequestId,
            () => model.ShiftId is not > 0 ? RejectField<ShiftDifferenceResultDTO>(nameof(model.ShiftId), ResponseMessages.NotFound)
                : ShiftRules.IsWholeMoney(model.CountedCash) ? null : RejectField<ShiftDifferenceResultDTO>(nameof(model.CountedCash), ShiftRules.MsgForceCountedInvalid),
            async (requestId, timeout) =>
            {
                await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
                var (shift, stop) = await LoadForceTargetAsync<ShiftDifferenceResultDTO>(model.ShiftId!.Value, timeout, ct);
                if (stop is not null)
                    return stop;

                var counted = model.CountedCash!.Value;
                var cash = await ComputeCashAsync(shift!, ct);
                await WriteLogAsync(shift!, $"ForceViewDifference: quản lý xem chênh lệch ca {shift!.Id}, số đã nhập {ShiftRules.FormatMoney(counted)}", []);
                var result = ToDifference(shift, cash, counted);
                await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
                return ShiftAttempt<ShiftDifferenceResultDTO>.Done(APIResponseWith<ShiftDifferenceResultDTO>.StatusOk(result));
            }, ct);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-04-1…25: như Xem về người / trạng thái / khoản chi chờ; <c>ExpectedCashSeen</c> khác số tính lại ⇒ ERR-STATE <c>EXPECTED_CASH_DOI</c>; KHÔNG áp CF-05, không người duyệt, không <c>ShiftCloseRequest</c>.
    /// Ca → Closed: <c>CloseKind</c> 1, <c>ClosedByUserId</c> = quản lý, <c>ApprovedByUserId</c> trống, <c>ForceReason</c> = lý do, <c>DifferenceReason</c> = lý do khi chênh lệch khác 0, <c>ThresholdAtClose</c> đọc trong chính giao dịch, <c>FirstCountedCash</c> ghi khi còn trống, <c>RecountCount</c> không đổi. EV-14.
    /// [Side-effect] UPDATE Shift, EV-14, nhật ký trước / sau + lý do, CommandRequest — một giao dịch.
    /// </remarks>
    public Task<APIResponse<ShiftSaveResultDTO>> ForceClose(ForceCloseShiftCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftSaveResultDTO>(model.RequestId, () => ValidateForceClose(model), (requestId, timeout) => RunForceCloseAsync(requestId, model, timeout, ct), ct);

    private static APIResponse<ShiftSaveResultDTO>? ValidateForceClose(ForceCloseShiftCommand model)
    {
        if (model.ShiftId is not > 0)
            return RejectField<ShiftSaveResultDTO>(nameof(model.ShiftId), ResponseMessages.NotFound);
        if (!ShiftRules.IsWholeMoney(model.CountedCash))
            return RejectField<ShiftSaveResultDTO>(nameof(model.CountedCash), ShiftRules.MsgForceCountedInvalid);
        if (model.ExpectedCashSeen is null)
            return RejectField<ShiftSaveResultDTO>(nameof(model.ExpectedCashSeen), "Vui lòng bấm Xem chênh lệch trước khi đóng cưỡng bức.");
        return ValidateReason<ShiftSaveResultDTO>(model.ForceReason, nameof(model.ForceReason), ShiftRules.MsgForceReasonRequired);
    }

    private async Task<ShiftAttempt<ShiftSaveResultDTO>> RunForceCloseAsync(string requestId, ForceCloseShiftCommand model, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var (shift, stop) = await LoadForceTargetAsync<ShiftSaveResultDTO>(model.ShiftId!.Value, timeout, ct);
        if (stop is not null)
            return stop;

        var counted = model.CountedCash!.Value;
        var cash = await ComputeCashAsync(shift!, ct);
        if (cash.Expected != model.ExpectedCashSeen)
            return await StateExpectedChangedAsync<ShiftSaveResultDTO>(requestId, shift!.Id, counted, ct);

        var setting = await GetSettingRowAsync(false, ct);
        var reason = ShiftRules.Clean(model.ForceReason)!;
        ApplyClose(shift!, cash, counted, EShiftCloseKind.Forced, _currentUser.UserId, null, reason, reason, null, setting?.DifferenceThreshold, AppClock.Now, (await _timeSystem.GetAsync(ct))?.Date);
        _shifts.Update(shift!);
        await _shifts.SaveChangesAsync(ct);
        await WriteLogAsync(shift!, $"ForceCloseShift: đóng cưỡng bức ca {shift!.Id}, đếm {ShiftRules.FormatMoney(counted)}, lý do {ChangeLogText.Quote(reason)}", ClosedFieldLines(shift, EShiftStatus.Open));

        var result = ClosedResult(shift);
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        await PublishClosedAsync(shift!, ct);   // EV-14 SAU nhật ký + lưu RequestId
        return ShiftAttempt<ShiftSaveResultDTO>.Done(APIResponseWith<ShiftSaveResultDTO>.StatusOk(result));
    }

    /// <summary>Nạp ca đích của quản lý dưới khoá độc quyền và kiểm các điều kiện CHUNG của Xem / Đóng cưỡng bức (R-10-04-3…5, 19): trả ca hoặc kết cục dừng.</summary>
    private async Task<(Shift? Shift, ShiftAttempt<TResult>? Stop)> LoadForceTargetAsync<TResult>(int shiftId, TimeSpan timeout, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        var probe = await _shifts.FirstOrDefaultAsync(x => x.Id == shiftId, cancellationToken: ct);   // khách sạn khác ⇒ không thấy
        if (probe is null)
            return (null, ShiftAttempt<TResult>.Done(RejectField<TResult>("ShiftId", ResponseMessages.NotFound)));

        var shift = await LockAndLoadAsync(shiftId, timeout, ct);
        if (shift is null)
            return (null, ShiftAttempt<TResult>.Done(RejectField<TResult>("ShiftId", ResponseMessages.NotFound)));
        if (shift.UserId == _currentUser.UserId)
            return (null, ShiftAttempt<TResult>.Done(Reject<TResult>(ShiftRules.CodeOwnShift, ShiftRules.MsgOwnShift)));
        if (shift.Status == EShiftStatus.PendingClose)
            return (null, ShiftAttempt<TResult>.Done(Reject<TResult>(ShiftRules.CodePendingCloseBlocked, ShiftRules.MsgPendingCloseBlocked)));
        if (shift.Status != EShiftStatus.Open)
            return (null, ShiftAttempt<TResult>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgStateFallback));

        var pending = await PendingPayoutCountAsync(shift.Id, ct);
        if (pending > 0)
            return (null, ShiftAttempt<TResult>.Done(Reject<TResult>(ShiftRules.CodePendingPayout, ShiftRules.PendingPayoutMessage(pending))));
        return (shift, null);
    }
}

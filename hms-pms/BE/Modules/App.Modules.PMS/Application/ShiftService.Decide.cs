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
    /// [Rule] R-10-03-1…16: người duyệt KHÁC chủ ca (<c>SAME_USER</c>, không lưu theo RequestId); ghi chú 1–500; TX-14 (khoá chia sẻ TimeSystem → khoá độc quyền Shift); ca còn PendingClose và yêu cầu còn Pending, nếu không ERR-STATE;
    /// tính lại <c>ExpectedCash</c> và so với yêu cầu (khác ⇒ ERR-STATE, yêu cầu giữ Pending). Hợp lệ: ca → Closed (<c>CloseKind</c> 0, <c>ClosedByUserId</c> = <c>ApprovedByUserId</c> = người duyệt, <c>ThresholdAtClose</c> = <c>ThresholdAtRequest</c>), yêu cầu → Approved, EV-14.
    /// [Side-effect] UPDATE Shift + ShiftCloseRequest, EV-14 trong tiến trình, nhật ký, CommandRequest — một giao dịch.
    /// </remarks>
    public Task<APIResponse<ShiftSaveResultDTO>> Approve(DecideShiftCloseRequestCommand model, CancellationToken ct = default)
        => DecideAsync(model, approve: true, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-03-14 / 15: như Duyệt về người, ghi chú, khoá và trạng thái; hợp lệ ⇒ yêu cầu → Rejected (<c>DecisionNote</c> = lý do), ca về Open. KHÔNG EV-14. [Side-effect] UPDATE Shift + ShiftCloseRequest, nhật ký, CommandRequest.</remarks>
    public Task<APIResponse<ShiftSaveResultDTO>> Reject(DecideShiftCloseRequestCommand model, CancellationToken ct = default)
        => DecideAsync(model, approve: false, ct);

    private Task<APIResponse<ShiftSaveResultDTO>> DecideAsync(DecideShiftCloseRequestCommand model, bool approve, CancellationToken ct)
        => ExecuteAsync<ShiftSaveResultDTO>(model.RequestId,
            () => model.CloseRequestId is not > 0
                ? RejectField<ShiftSaveResultDTO>(nameof(model.CloseRequestId), ResponseMessages.NotFound)
                : ValidateReason<ShiftSaveResultDTO>(model.DecisionNote, nameof(model.DecisionNote), approve ? ShiftRules.MsgApproveNoteRequired : ShiftRules.MsgRejectReasonRequired),
            (requestId, timeout) => RunDecideAsync(requestId, model, approve, timeout, ct), ct);

    private async Task<ShiftAttempt<ShiftSaveResultDTO>> RunDecideAsync(string requestId, DecideShiftCloseRequestCommand model, bool approve, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var requestId0 = model.CloseRequestId!.Value;
        var probe = await _closeRequests.FirstOrDefaultAsync(x => x.Id == requestId0, cancellationToken: ct);
        if (probe is null)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(RejectField<ShiftSaveResultDTO>(nameof(model.CloseRequestId), ResponseMessages.NotFound));

        var shift = await LockAndLoadAsync(probe.ShiftId, timeout, ct);
        var request = await _closeRequests.FirstOrDefaultAsync(x => x.Id == requestId0, asNoTracking: false, cancellationToken: ct);
        if (shift is null || request is null)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(RejectField<ShiftSaveResultDTO>(nameof(model.CloseRequestId), ResponseMessages.NotFound));

        var me = _currentUser.UserId;
        if (shift.UserId == me)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeSameUser, ShiftRules.MsgSameUser));
        if (shift.Status != EShiftStatus.PendingClose || request.Status != EShiftCloseRequestStatus.Pending)
            return ShiftAttempt<ShiftSaveResultDTO>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgStateFallback);

        var now = AppClock.Now;
        var businessDate = (await _timeSystem.GetAsync(ct))?.Date;   // ngày hệ thống để HIỂN THỊ (decisions #45)
        var note = ShiftRules.Clean(model.DecisionNote)!;
        ShiftSaveResultDTO result;
        var closedNow = false;
        if (approve)
        {
            var cash = await ComputeCashAsync(shift, ct);
            if (cash.Expected != request.ExpectedCash)
                return ShiftAttempt<ShiftSaveResultDTO>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgRequestDataChanged);

            ApplyClose(shift, cash, request.CountedCash, EShiftCloseKind.Normal, me, me, request.DifferenceReason, null, request.CloseNote, request.ThresholdAtRequest, now, businessDate);
            request.Status = EShiftCloseRequestStatus.Approved;
            request.DecisionNote = note;
            request.UpdatedDate = now;
            request.DecidedBusinessDate = businessDate;
            request.UpdatedUser = me;
            _closeRequests.Update(request);
            _shifts.Update(shift);
            await _shifts.SaveChangesAsync(ct);
            var lines = ClosedFieldLines(shift, EShiftStatus.PendingClose);
            lines.Add("Yêu cầu đóng ca: Chờ duyệt → Đã duyệt");
            await WriteLogAsync(shift, $"ApproveShift: duyệt đóng ca {shift.Id}, ghi chú {ChangeLogText.Quote(note)}", lines);
            result = ClosedResult(shift);
            result.CloseRequestId = request.Id;
            closedNow = true;
        }
        else
        {
            request.Status = EShiftCloseRequestStatus.Rejected;
            request.DecisionNote = note;
            request.UpdatedDate = now;
            request.DecidedBusinessDate = businessDate;
            request.UpdatedUser = me;
            shift.Status = EShiftStatus.Open;
            _closeRequests.Update(request);
            _shifts.Update(shift);
            await _shifts.SaveChangesAsync(ct);
            await WriteLogAsync(shift, $"RejectShift: từ chối đóng ca {shift.Id}, lý do {ChangeLogText.Quote(note)}", ["Trạng thái: Chờ duyệt đóng → Đang mở", "Yêu cầu đóng ca: Chờ duyệt → Từ chối"]);
            result = new ShiftSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, ShiftId = shift.Id, Status = shift.Status, CloseRequestId = request.Id };
        }

        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        if (closedNow)
            await PublishClosedAsync(shift, ct);   // EV-14 SAU nhật ký + lưu RequestId
        return ShiftAttempt<ShiftSaveResultDTO>.Done(APIResponseWith<ShiftSaveResultDTO>.StatusOk(result));
    }
}

using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-01-5…22: kiểm đầu vào → tra RequestId → TX-14 {khoá chia sẻ TimeSystem → (CF-44: khoá độc quyền mọi ca khách sạn) → kiểm chưa có ca chưa đóng → số bàn giao + lý do → ca định nghĩa cùng khách sạn, đang dùng → INSERT Shift → nhật ký OpenShift → CommandRequest}.
    /// Chỉ mục duy nhất lọc <c>UX_Shift_HotelId_UserId_Open</c> là chốt cuối: hai lệnh cùng lúc ⇒ MỘT lệnh qua, lệnh kia ERR-STATE (R-10-01-7). [Side-effect] Một giao dịch; lõi từ chối nhật ký ⇒ lùi cả lượt.
    /// </remarks>
    public Task<APIResponse<ShiftSaveResultDTO>> Open(OpenShiftCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftSaveResultDTO>(model.RequestId, () => ValidateOpen(model), (requestId, timeout) => RunOpenAsync(requestId, model, timeout, ct), ct, async () =>
        {
            var existing = await FindMyUnclosedAsync(ct);
            return (ShiftRules.ReasonAlreadyOpen, existing is null ? ShiftRules.MsgStateFallback : ShiftRules.AlreadyOpenMessage(existing.OpenedAt));
        });

    private static APIResponse<ShiftSaveResultDTO>? ValidateOpen(OpenShiftCommand model)
    {
        if (!ShiftRules.IsWholeMoney(model.OpeningCash))
            return RejectField<ShiftSaveResultDTO>(nameof(model.OpeningCash), ShiftRules.MsgOpeningCashInvalid);
        if (ShiftRules.Clean(model.OpeningReason) is { Length: > ShiftRules.TextMaxLength })
            return RejectField<ShiftSaveResultDTO>(nameof(model.OpeningReason), ShiftRules.MsgReasonTooLong);
        if (ShiftRules.Clean(model.OpenNote) is { Length: > ShiftRules.TextMaxLength })
            return RejectField<ShiftSaveResultDTO>(nameof(model.OpenNote), ShiftRules.MsgOpenNoteTooLong);
        return null;
    }

    private async Task<ShiftAttempt<ShiftSaveResultDTO>> RunOpenAsync(string requestId, OpenShiftCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var me = _currentUser.UserId;
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);   // khoá 1 (R-10-01-18): Mở ca không xen vào Đóng ngày
        var setting = await GetSettingRowAsync(false, ct);
        var shared = ShiftRules.IsSharedDrawer(setting);
        if (shared)
            await _rowLock.LockHotelShiftsAsync(timeout, ct);   // khoá 2 (R-10-01-11): hai lệnh cùng lúc chỉ một lệnh qua

        var own = await FindMyUnclosedAsync(ct);
        if (own is not null)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeAlreadyOpen, ShiftRules.AlreadyOpenMessage(own.OpenedAt)));

        if (shared)
        {
            var others = await _shifts.SearchTopAsync(1, x => x.UserId != me && x.Status != EShiftStatus.Closed, q => q.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id), cancellationToken: ct);
            if (others.FirstOrDefault() is { } other)
            {
                var names = await UserNamesAsync([other.UserId], ct);
                return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeSharedDrawerBusy, ShiftRules.SharedDrawerMessage(NameOf(names, other.UserId), other.OpenedAt)));
            }
        }

        var opening = model.OpeningCash!.Value;
        var suggested = (await HandoverSourceAsync(me, shared, ct))?.CountedCash;
        var reason = ShiftRules.Clean(model.OpeningReason);
        if (suggested is { } handover && opening != handover)
        {
            if (reason is null)
                return ShiftAttempt<ShiftSaveResultDTO>.Done(RejectField<ShiftSaveResultDTO>(nameof(model.OpeningReason), ShiftRules.OpeningReasonMessage(handover)));
        }
        else
        {
            reason = null;   // chưa có số bàn giao / bằng số bàn giao ⇒ không cần lý do (R-10-01-12)
        }

        if (model.ShiftDefinitionId is { } definitionId)
        {
            try
            {
                await _definitions.RequireSameHotelAsync(definitionId, ct);   // khách sạn khác ⇒ 403 (R-10-01-3)
            }
            catch (HotelReferenceNotFoundException)
            {
                return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeDefinitionInactive, ShiftRules.MsgDefinitionInactive));
            }

            var definition = await _definitions.FirstOrDefaultAsync(x => x.Id == definitionId, cancellationToken: ct);
            if (definition is not { IsActive: true })
                return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeDefinitionInactive, ShiftRules.MsgDefinitionInactive));
        }

        var now = AppClock.Now;
        var businessDate = (await _timeSystem.GetAsync(ct))?.Date;   // chỉ để hiển thị, KHÔNG so / chặn (R-10-01-4; decisions #43)
        var shift = new Shift
        {
            UserId = me, Status = EShiftStatus.Open, OpenedAt = now, BusinessDate = businessDate, OpeningCash = opening, OpeningReason = reason, OpenNote = ShiftRules.Clean(model.OpenNote),
            SuggestedOpeningCash = suggested, ShiftDefinitionId = model.ShiftDefinitionId, CreatedDate = now, CreatedUser = me,
        };
        await _shifts.AddAsync(shift, ct);   // HotelId do repository có phạm vi đóng dấu (A-83)
        await _shifts.SaveChangesAsync(ct);

        var lines = new List<string> { $"Tiền đầu ca: → {ShiftRules.FormatMoney(opening)}" };
        if (reason is not null)
            lines.Add($"Lý do khác số bàn giao: → {ChangeLogText.Quote(reason)}");
        if (shift.OpenNote is not null)
            lines.Add($"Ghi chú mở ca: → {ChangeLogText.Quote(shift.OpenNote)}");
        await WriteLogAsync(shift, $"OpenShift: mở ca {shift.Id}, tiền đầu ca {ShiftRules.FormatMoney(opening)}", lines);

        var result = new ShiftSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, ShiftId = shift.Id, Status = shift.Status };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return ShiftAttempt<ShiftSaveResultDTO>.Done(APIResponseWith<ShiftSaveResultDTO>.StatusOk(result));
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-01-25…28: chỉ chủ ca, ca còn Open (PendingClose / Closed ⇒ ERR-STATE); lý do 1–500; số mới khác số cũ; TX-14 với khoá độc quyền dòng ca; ghi <c>OpeningCash</c> mới + ĐÚNG MỘT dòng <c>ShiftOpeningEdit</c>.
    /// [Side-effect] UPDATE Shift, INSERT ShiftOpeningEdit, nhật ký (số cũ → mới + lý do), CommandRequest — một giao dịch.
    /// </remarks>
    public Task<APIResponse<ShiftSaveResultDTO>> EditOpening(EditShiftOpeningCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftSaveResultDTO>(model.RequestId, () => ValidateEditOpening(model), (requestId, timeout) => RunEditOpeningAsync(requestId, model, timeout, ct), ct);

    private static APIResponse<ShiftSaveResultDTO>? ValidateEditOpening(EditShiftOpeningCommand model)
    {
        if (!ShiftRules.IsWholeMoney(model.NewOpeningCash))
            return RejectField<ShiftSaveResultDTO>(nameof(model.NewOpeningCash), ShiftRules.MsgOpeningCashInvalid);
        var reason = ShiftRules.Clean(model.EditReason);
        if (reason is null)
            return RejectField<ShiftSaveResultDTO>(nameof(model.EditReason), ShiftRules.MsgEditReasonRequired);
        if (reason.Length > ShiftRules.TextMaxLength)
            return RejectField<ShiftSaveResultDTO>(nameof(model.EditReason), ShiftRules.MsgReasonTooLong);
        return null;
    }

    private async Task<ShiftAttempt<ShiftSaveResultDTO>> RunEditOpeningAsync(string requestId, EditShiftOpeningCommand model, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var probe = await FindMyUnclosedAsync(ct);
        if (probe is null)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(Reject<ShiftSaveResultDTO>(ShiftRules.CodeNoOpenShift, ShiftRules.MsgNoOpenShift));

        var shift = await LockAndLoadAsync(probe.Id, timeout, ct);
        if (shift is null || shift.Status != EShiftStatus.Open)
            return ShiftAttempt<ShiftSaveResultDTO>.State(ShiftRules.ReasonStateChanged, ShiftRules.MsgStateFallback);

        var newCash = model.NewOpeningCash!.Value;
        if (newCash == shift.OpeningCash)
            return ShiftAttempt<ShiftSaveResultDTO>.Done(RejectField<ShiftSaveResultDTO>(nameof(model.NewOpeningCash), ShiftRules.MsgNewEqualsOld));

        var now = AppClock.Now;
        var me = _currentUser.UserId;
        var reason = ShiftRules.Clean(model.EditReason)!;
        var oldCash = shift.OpeningCash;
        shift.OpeningCash = newCash;
        shift.UpdatedDate = now;
        shift.UpdatedUser = me;
        _shifts.Update(shift);
        await _openingEdits.AddAsync(new ShiftOpeningEdit { ShiftId = shift.Id, OldOpeningCash = oldCash, NewOpeningCash = newCash, EditReason = reason, CreatedDate = now, BusinessDate = (await _timeSystem.GetAsync(ct))?.Date, CreatedUser = me }, ct);
        await _shifts.SaveChangesAsync(ct);

        await WriteLogAsync(shift, $"EditOpening: sửa tiền đầu ca của ca {shift.Id}, lý do {ChangeLogText.Quote(reason)}", [$"Tiền đầu ca: {ShiftRules.FormatMoney(oldCash)} → {ShiftRules.FormatMoney(newCash)}"]);

        var result = new ShiftSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, ShiftId = shift.Id, Status = shift.Status };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return ShiftAttempt<ShiftSaveResultDTO>.Done(APIResponseWith<ShiftSaveResultDTO>.StatusOk(result));
    }
}

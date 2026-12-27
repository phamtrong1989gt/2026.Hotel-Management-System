using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ShiftCashMovementService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-08-2…11 / 20 / 22: kiểm đầu vào (loại, số tiền, lý do, người nhận) TRƯỚC khoá → TX-14 {khoá chia sẻ TimeSystem → ca chưa đóng của tôi (không có ⇒ CA_CHUA_MO; PendingClose ⇒ CA_CHO_DUYET — không lưu) → khoá độc quyền Shift → ca không còn Open ⇒ ERR-STATE (lưu)
    /// → CF-19: Chi LỚN HƠN hạn mức ⇒ Chờ xác nhận → INSERT → nhật ký AddCashMovement → CommandRequest}. [Side-effect] Một giao dịch; không tạo Transaction (R-10-08-8).
    /// </remarks>
    public Task<APIResponse<ShiftCashMovementSaveResultDTO>> Add(AddShiftCashMovementCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftCashMovementSaveResultDTO>(model.RequestId, () => ValidateAdd(model), (requestId, timeout) => RunAddAsync(requestId, model, timeout, ct), ct);

    /// <summary>Kiểm đầu vào K32 độc lập giao diện, TRƯỚC khoá (R-10-08-4…6): loại 0 / 1, số tiền nguyên 1..13 chữ số, lý do 1–500 sau khi cắt, người nhận chỉ Nộp két và ≤ 200 sau khi cắt. Trả lỗi (không lưu RequestId) hoặc null.</summary>
    private static APIResponse<ShiftCashMovementSaveResultDTO>? ValidateAdd(AddShiftCashMovementCommand model)
    {
        if (model.Type is not { } type || !Enum.IsDefined(type))
            return Reject<ShiftCashMovementSaveResultDTO>(ShiftCashMovementRules.CodeTypeInvalid, ShiftCashMovementRules.MsgTypeInvalid);
        if (!ShiftCashMovementRules.IsValidAmount(model.Amount))
            return RejectField<ShiftCashMovementSaveResultDTO>(nameof(model.Amount), ShiftCashMovementRules.MsgAmountInvalid, ShiftCashMovementRules.CodeAmountInvalid);
        var reason = ShiftRules.Clean(model.Reason);
        if (reason is null)
            return RejectField<ShiftCashMovementSaveResultDTO>(nameof(model.Reason), ShiftCashMovementRules.MsgReasonRequired, ShiftCashMovementRules.CodeRequired);
        if (reason.Length > ShiftRules.TextMaxLength)
            return RejectField<ShiftCashMovementSaveResultDTO>(nameof(model.Reason), ShiftRules.MsgReasonTooLong, ShiftCashMovementRules.CodeLength);
        var recipient = ShiftRules.Clean(model.Recipient);
        if (recipient is not null && (type == EShiftCashMovementType.ChiTienMat || recipient.Length > ShiftCashMovementRules.RecipientMaxLength))
            return RejectField<ShiftCashMovementSaveResultDTO>(nameof(model.Recipient), ShiftCashMovementRules.MsgRecipientInvalid, ShiftCashMovementRules.CodeRecipientInvalid);
        return null;
    }

    /// <summary>Thân TX-14 của K32: khoá chia sẻ TimeSystem → ca chưa đóng của tôi (CA_CHUA_MO / CA_CHO_DUYET — không lưu) → khoá độc quyền Shift → ca phải còn Open (ERR-STATE) → CF-19 → INSERT → nhật ký → CommandRequest OK.</summary>
    private async Task<ShiftAttempt<ShiftCashMovementSaveResultDTO>> RunAddAsync(string requestId, AddShiftCashMovementCommand model, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);   // khoá 1 (R-10-08-20): ghi khoản không xen vào Đóng ngày
        var probe = await FindMyUnclosedAsync(ct);
        if (probe is null)
            return Done(Reject<ShiftCashMovementSaveResultDTO>(ShiftRules.CodeNoOpenShift, ShiftRules.MsgNoOpenShift));
        if (probe.Status == EShiftStatus.PendingClose)
            return Done(Reject<ShiftCashMovementSaveResultDTO>(ShiftCashMovementRules.CodePendingClose, ShiftCashMovementRules.MsgPendingClose));

        var shift = await LockAndLoadShiftAsync(probe.Id, timeout, ct);   // khoá 2: độc quyền dòng Shift
        if (shift is null || shift.Status != EShiftStatus.Open || shift.UserId != _currentUser.UserId)
            return ShiftAttempt<ShiftCashMovementSaveResultDTO>.State(ShiftCashMovementRules.ReasonShiftChanged, ShiftRules.MsgStateFallback);

        var type = model.Type!.Value;
        var amount = model.Amount!.Value;
        var limit = (await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct))?.PayoutApprovalLimit;
        var overLimit = ShiftCashMovementRules.NeedsApproval(type, amount, limit);
        var now = AppClock.Now;
        var me = _currentUser.UserId;
        var movement = new ShiftCashMovement
        {
            ShiftId = shift.Id, Type = type, Amount = amount, Reason = ShiftRules.Clean(model.Reason)!,
            Recipient = type == EShiftCashMovementType.NopKet ? ShiftRules.Clean(model.Recipient) : null,
            IsVoided = false, ApprovalStatus = overLimit ? EShiftCashApprovalStatus.Pending : null, CreatedDate = now, BusinessDate = (await _timeSystem.GetAsync(ct))?.Date, CreatedUser = me,
        };
        await _movements.AddAsync(movement, ct);   // HotelId do repository có phạm vi đóng dấu (A-83)
        await _movements.SaveChangesAsync(ct);

        var lines = new List<string>
        {
            $"Loại: → {(type == EShiftCashMovementType.NopKet ? "Nộp quỹ" : "Chi tiền mặt")}",
            $"Số tiền: → {ShiftRules.FormatMoney(amount)}",
            $"Lý do: → {ChangeLogText.Quote(movement.Reason)}",
            $"Xác nhận: → {(overLimit ? "Chờ xác nhận" : "trống")}",
        };
        if (movement.Recipient is not null)
            lines.Add($"Người nhận: → {ChangeLogText.Quote(movement.Recipient)}");
        await WriteLogAsync(movement.Id, $"AddCashMovement: ghi khoản {movement.Id} vào ca {shift.Id}", lines);

        var result = new ShiftCashMovementSaveResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, MovementId = movement.Id, ShiftId = shift.Id, ApprovalStatus = movement.ApprovalStatus,
            OverLimit = overLimit, PayoutApprovalLimit = overLimit ? limit : null,
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        var response = APIResponseWith<ShiftCashMovementSaveResultDTO>.StatusOk(result);
        if (overLimit)
            response.Message = ShiftCashMovementRules.OverLimitMessage(limit!.Value);
        return Done(response);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-08-12…14 / 20 / 31: lý do huỷ 1–500 TRƯỚC khoá → TX-14 {khoá chia sẻ TimeSystem → khoản cùng khách sạn (khác ⇒ 403) → chủ ca (khác ⇒ NOT_SHIFT_OWNER) → ca PendingClose ⇒ CA_CHO_DUYET → khoá độc quyền Shift
    /// → ca không còn Open / khoản đã huỷ / Bị từ chối ⇒ ERR-STATE → IsVoided + VoidReason + UpdatedDate / UpdatedUser → nhật ký trước / sau → CommandRequest}. [Side-effect] KHÔNG xoá dòng.
    /// </remarks>
    public Task<APIResponse<ShiftCashMovementSaveResultDTO>> Void(VoidShiftCashMovementCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftCashMovementSaveResultDTO>(model.RequestId,
            () => model.MovementId is not > 0
                ? RejectField<ShiftCashMovementSaveResultDTO>(nameof(model.MovementId), ShiftCashMovementRules.MsgNotFound)
                : ValidateNote(model.VoidReason, nameof(model.VoidReason), ShiftCashMovementRules.MsgVoidReasonRequired, ShiftCashMovementRules.CodeVoidReasonRequired),
            (requestId, timeout) => RunVoidAsync(requestId, model, timeout, ct), ct);

    /// <summary>Thân TX-14 của K33: khoá chia sẻ TimeSystem → khoản cùng khách sạn (403) → chủ ca / ca chờ duyệt (không lưu) → khoá độc quyền Shift CỦA KHOẢN → ca Open + khoản huỷ được (ERR-STATE) → nhật ký → IsVoided / VoidReason / UpdatedDate / UpdatedUser → CommandRequest OK.</summary>
    private async Task<ShiftAttempt<ShiftCashMovementSaveResultDTO>> RunVoidAsync(string requestId, VoidShiftCashMovementCommand model, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var id = model.MovementId!.Value;
        await _movements.RequireSameHotelAsync(id, ct);   // khách sạn khác ⇒ 403; không còn ⇒ NOT_FOUND (R-10-08-28)
        var probe = await _movements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
        var probeShift = probe is null ? null : await _shifts.FirstOrDefaultAsync(x => x.Id == probe.ShiftId, cancellationToken: ct);
        if (probe is null || probeShift is null)
            return Done(Reject<ShiftCashMovementSaveResultDTO>(ShiftCashMovementRules.CodeNotFound, ShiftCashMovementRules.MsgNotFound));
        var me = _currentUser.UserId;
        if (probeShift.UserId != me)
            return Done(Reject<ShiftCashMovementSaveResultDTO>(ShiftCashMovementRules.CodeNotShiftOwner, ShiftCashMovementRules.MsgNotShiftOwner));
        if (probeShift.Status == EShiftStatus.PendingClose)
            return Done(Reject<ShiftCashMovementSaveResultDTO>(ShiftCashMovementRules.CodePendingClose, ShiftCashMovementRules.MsgPendingClose));

        var shift = await LockAndLoadShiftAsync(probe.ShiftId, timeout, ct);
        var movement = await _movements.FirstOrDefaultAsync(x => x.Id == id, asNoTracking: false, cancellationToken: ct);
        if (shift is null || movement is null || shift.Status != EShiftStatus.Open)
            return ShiftAttempt<ShiftCashMovementSaveResultDTO>.State(ShiftCashMovementRules.ReasonShiftChanged, ShiftRules.MsgStateFallback);
        if (!ShiftCashMovementRules.CanVoid(movement))
            return ShiftAttempt<ShiftCashMovementSaveResultDTO>.State(ShiftCashMovementRules.ReasonMovementChanged, ShiftRules.MsgStateFallback);

        var reason = ShiftRules.Clean(model.VoidReason)!;
        var now = AppClock.Now;
        await WriteLogAsync(movement.Id, $"VoidCashMovement: huỷ khoản {movement.Id} của ca {shift.Id}", ["Đã huỷ: không → có", $"Lý do huỷ: → {ChangeLogText.Quote(reason)}"]);
        movement.IsVoided = true;
        movement.VoidReason = reason;
        movement.UpdatedDate = now;
        movement.VoidedBusinessDate = (await _timeSystem.GetAsync(ct))?.Date;
        movement.UpdatedUser = me;
        _movements.Update(movement);
        await _movements.SaveChangesAsync(ct);

        var result = new ShiftCashMovementSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, MovementId = movement.Id, ShiftId = shift.Id, ApprovalStatus = movement.ApprovalStatus, IsVoided = true };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(APIResponseWith<ShiftCashMovementSaveResultDTO>.StatusOk(result));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-08-15…17 / 19 / 31: xem <see cref="DecideAsync"/>; ApprovalStatus 1 — khoản VẪN tính vào tiền kỳ vọng. [Side-effect] UPDATE khoản, nhật ký, CommandRequest — một giao dịch.</remarks>
    public Task<APIResponse<ShiftCashMovementSaveResultDTO>> Confirm(DecideShiftCashMovementCommand model, CancellationToken ct = default)
        => DecideAsync(model, EShiftCashApprovalStatus.Confirmed, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-10-08-15…18: như Xác nhận; ApprovalStatus 2 (cuối) — khoản thôi tính vào TotalPayout / ExpectedCash (DEV CHỐT 2). [Side-effect] như Xác nhận.</remarks>
    public Task<APIResponse<ShiftCashMovementSaveResultDTO>> Reject(DecideShiftCashMovementCommand model, CancellationToken ct = default)
        => DecideAsync(model, EShiftCashApprovalStatus.Rejected, ct);

    /// <summary>
    /// K34 / K35 chung: ghi chú 1–500 TRƯỚC khoá → TX-14 {khoá chia sẻ TimeSystem → khoản cùng khách sạn (khác ⇒ 403) → người thực hiện = người chi ⇒ SAME_USER (không lưu) → khoá độc quyền Shift của khoản
    /// → khoản không còn Chờ xác nhận / đã huỷ / ca không Open ⇒ ERR-STATE → ApprovalStatus + DecidedByUserId + DecidedAt + DecisionNote (KHÔNG đổi UpdatedDate — R-10-08-32) → nhật ký → CommandRequest}.
    /// </summary>
    private Task<APIResponse<ShiftCashMovementSaveResultDTO>> DecideAsync(DecideShiftCashMovementCommand model, EShiftCashApprovalStatus decision, CancellationToken ct)
        => ExecuteAsync<ShiftCashMovementSaveResultDTO>(model.RequestId,
            () => model.MovementId is not > 0
                ? RejectField<ShiftCashMovementSaveResultDTO>(nameof(model.MovementId), ShiftCashMovementRules.MsgNotFound)
                : ValidateNote(model.DecisionNote, nameof(model.DecisionNote), ShiftCashMovementRules.MsgDecisionNoteRequired, ShiftCashMovementRules.CodeDecisionNoteRequired),
            (requestId, timeout) => RunDecideAsync(requestId, model, decision, timeout, ct), ct);

    /// <summary>Thân TX-14 của K34 / K35: khoá chia sẻ TimeSystem → khoản cùng khách sạn (403) → người thực hiện ≠ người chi (SAME_USER, không lưu) → khoá độc quyền Shift CỦA KHOẢN → khoản còn Chờ xác nhận, chưa huỷ, ca Open (ERR-STATE) → nhật ký → ApprovalStatus / DecidedByUserId / DecidedAt / DecisionNote → CommandRequest OK.</summary>
    private async Task<ShiftAttempt<ShiftCashMovementSaveResultDTO>> RunDecideAsync(string requestId, DecideShiftCashMovementCommand model, EShiftCashApprovalStatus decision, TimeSpan timeout, CancellationToken ct)
    {
        await _rowLock.LockSystemTimeSharedAsync(timeout, ct);
        var id = model.MovementId!.Value;
        await _movements.RequireSameHotelAsync(id, ct);   // khách sạn khác ⇒ 403; không còn ⇒ NOT_FOUND
        var probe = await _movements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
        if (probe is null)
            return Done(Reject<ShiftCashMovementSaveResultDTO>(ShiftCashMovementRules.CodeNotFound, ShiftCashMovementRules.MsgNotFound));
        var me = _currentUser.UserId;
        if (probe.CreatedUser == me)
            return Done(Reject<ShiftCashMovementSaveResultDTO>(ShiftCashMovementRules.CodeSameUser, ShiftCashMovementRules.MsgSameUser));

        var shift = await LockAndLoadShiftAsync(probe.ShiftId, timeout, ct);
        var movement = await _movements.FirstOrDefaultAsync(x => x.Id == id, asNoTracking: false, cancellationToken: ct);
        if (shift is null || movement is null || shift.Status != EShiftStatus.Open)
            return ShiftAttempt<ShiftCashMovementSaveResultDTO>.State(ShiftCashMovementRules.ReasonShiftChanged, ShiftRules.MsgStateFallback);
        if (!ShiftCashMovementRules.IsPendingDecision(movement))
            return ShiftAttempt<ShiftCashMovementSaveResultDTO>.State(ShiftCashMovementRules.ReasonMovementChanged, ShiftRules.MsgStateFallback);

        var note = ShiftRules.Clean(model.DecisionNote)!;
        var action = decision == EShiftCashApprovalStatus.Confirmed ? "ConfirmCashMovement: xác nhận" : "RejectCashMovement: từ chối";
        await WriteLogAsync(movement.Id, $"{action} khoản chi {movement.Id} của ca {shift.Id}",
            [$"Xác nhận: Chờ xác nhận → {(decision == EShiftCashApprovalStatus.Confirmed ? "Đã xác nhận" : "Bị từ chối")}", $"Người quyết định: → {(await UserNamesAsync([me], ct)).GetValueOrDefault(me)}", $"Ghi chú quyết định: → {ChangeLogText.Quote(note)}"]);
        movement.ApprovalStatus = decision;
        movement.DecidedByUserId = me;
        movement.DecidedAt = AppClock.Now;
        movement.DecidedBusinessDate = (await _timeSystem.GetAsync(ct))?.Date;
        movement.DecisionNote = note;
        _movements.Update(movement);
        await _movements.SaveChangesAsync(ct);

        var result = new ShiftCashMovementSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, MovementId = movement.Id, ShiftId = shift.Id, ApprovalStatus = decision };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(APIResponseWith<ShiftCashMovementSaveResultDTO>.StatusOk(result));
    }

    /// <summary>Lý do / ghi chú bắt buộc 1–500 ký tự sau khi cắt (R-10-08-12 / 16) — lỗi dưới ô, không lưu.</summary>
    private static APIResponse<ShiftCashMovementSaveResultDTO>? ValidateNote(string? value, string field, string requiredMessage, string requiredCode)
    {
        var text = ShiftRules.Clean(value);
        if (text is null)
            return RejectField<ShiftCashMovementSaveResultDTO>(field, requiredMessage, requiredCode);
        return text.Length > ShiftRules.TextMaxLength ? RejectField<ShiftCashMovementSaveResultDTO>(field, ShiftRules.MsgReasonTooLong, ShiftCashMovementRules.CodeLength) : null;
    }

    /// <summary>Kết thúc lượt TX-14 bằng phản hồi cuối (thành công hoặc từ chối KHÔNG lưu theo RequestId).</summary>
    private static ShiftAttempt<ShiftCashMovementSaveResultDTO> Done(APIResponse<ShiftCashMovementSaveResultDTO> response) => ShiftAttempt<ShiftCashMovementSaveResultDTO>.Done(response);
}

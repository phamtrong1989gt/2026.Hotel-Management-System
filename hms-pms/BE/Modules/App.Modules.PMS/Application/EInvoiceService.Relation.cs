using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class EInvoiceService
{
    /// <inheritdoc />
    /// <remarks>[Rule] K37 nháp điều chỉnh — R-09-03-3, 4, 7, 13, 18. [Side-effect] TX-15: một EInvoice Draft RelationType 0, CHƯA bill / dòng; nhật ký CreateInvoiceDraft.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> CreateAdjustment(CreateEInvoiceRelationCommand command, CancellationToken ct = default)
        => CreateRelationAsync(command, EInvoiceRelationType.Adjustment, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K37 nháp thay thế — R-09-03-3, 4, 11, 13, 18. [Side-effect] TX-15: Draft RelationType 1 + mọi bill của gốc + dòng dựng lại theo số tiền hiện tại (VW-05).</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> CreateReplacement(CreateEInvoiceRelationCommand command, CancellationToken ct = default)
        => CreateRelationAsync(command, EInvoiceRelationType.Replacement, ct);

    /// <summary>Tạo hoá đơn điều chỉnh / thay thế cho một hoá đơn đã phát hành.</summary>
    private Task<APIResponse<EInvoiceWriteResultDTO>> CreateRelationAsync(CreateEInvoiceRelationCommand command, EInvoiceRelationType type, CancellationToken ct)
        => ExecuteAsync(command.RequestId, () => ValidateReason(command.Reason), async (requestId, timeout) =>
        {
            var originalId = command.OriginalId!.Value;
            var day = await BeginTx15Async([], [], [originalId], null, timeout, ct);
            var original = await LoadTrackedAsync(originalId, ct);
            var allowed = type == EInvoiceRelationType.Adjustment ? original.Status is EInvoiceStatus.Issued or EInvoiceStatus.Adjusted : original.Status == EInvoiceStatus.Issued;
            if (!allowed)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            if (AgreementDateIssue(command.AgreementDate, day) is { } dateIssue)
                return dateIssue;
            var (_, adapter, _) = await SnapshotAdapterAsync(original, ct);
            var supported = adapter is not null && (type == EInvoiceRelationType.Adjustment ? adapter.Capabilities.SupportsAdjust : adapter.Capabilities.SupportsReplace);
            if (!supported)
                return Reject(EInvoiceRules.CodeOperationNotSupported, EInvoiceRules.MsgOperationNotSupported);
            if (await _invoices.AnyAsync(x => x.RelatedInvoiceId == originalId && (x.Status == EInvoiceStatus.Draft || x.Status == EInvoiceStatus.Signed), ct))
                return Reject(EInvoiceRules.CodeRelationOpenExists, EInvoiceRules.MsgRelationOpenExists);

            var draft = new EInvoice
            {
                InvoiceType = original.InvoiceType,
                HasTaxAuthorityCode = original.HasTaxAuthorityCode,
                InvoiceDate = day,
                Status = EInvoiceStatus.Draft,
                PaymentMethod = original.PaymentMethod,
                LinesMerged = type == EInvoiceRelationType.Replacement && original.LinesMerged,
                RelatedInvoiceId = originalId,
                RelationType = (byte)type,
                RelationReason = command.Reason!.Trim(),
                RelationAgreementRef = Clean(command.AgreementRef),
                RelationAgreementDate = command.AgreementDate is { } d ? DateOnly.FromDateTime(d) : null,
                BuyerName = original.BuyerName, BuyerTaxCode = original.BuyerTaxCode, BuyerAddress = original.BuyerAddress, BuyerIdCard = original.BuyerIdCard, BuyerIdType = original.BuyerIdType,
                BuyerBudgetUnitCode = original.BuyerBudgetUnitCode, BuyerEmail = original.BuyerEmail, BuyerSourceType = original.BuyerSourceType, BuyerSourceId = original.BuyerSourceId,
                BuyerKind = original.BuyerKind, BuyerNationalityId = original.BuyerNationalityId, BuyerNationality = original.BuyerNationality,
                RoomNightsGrouped = type == EInvoiceRelationType.Replacement && original.RoomNightsGrouped,
                AmountInWords = EInvoiceMath.AmountInWords(0),
                CreatedDate = AppClock.Now,
                CreatedUser = _currentUser.UserId,
            };
            List<EInvoiceBuiltLine> lines = [];
            List<EInvoiceBillKey> keys = [];
            if (type == EInvoiceRelationType.Replacement)
            {
                keys = Keys(await _invoiceBills.GetAllAsync(x => x.EInvoiceId == originalId, ct));
                var content = await BuildContentAsync(keys, draft.LinesMerged, draft.RoomNightsGrouped, [originalId], ct);
                var settings = await SettingsAsync(ct);
                if (content.HasBlock)
                    return RejectIssues(content.Issues);
                if (content.Lines.Count > settings.MaxLinesPerInvoice || content.OrderCount > settings.MaxOrdersPerInvoice)
                    return Reject(EInvoiceRules.CodeReplacementOverLimit, EInvoiceRules.MsgReplacementOverLimit(content.Lines.Count > settings.MaxLinesPerInvoice ? settings.MaxLinesPerInvoice : settings.MaxOrdersPerInvoice));
                if (TotalIssue(content.Total, allowNonPositive: false) is { } bad)
                    return Reject(bad.Code, bad.Message);
                lines = content.Lines;
                ApplyTotals(draft, lines);
            }
            await _invoices.AddAsync(draft, ct);
            await _invoices.SaveChangesAsync(ct);
            if (keys.Count > 0)
                await WriteContentAsync(draft, lines, keys, ct);
            var typeName = type.ToDisplayName();
            await WriteLogAsync(draft.Id, $"{EInvoiceRules.ActionCreateDraft}: lập nháp {typeName.ToLowerInvariant()} số {draft.Id} cho hoá đơn {original.InvoiceNumber} (mã {originalId})",
                [$"Trạng thái: {ChangeLogText.Empty} → {EInvoiceStatus.Draft.ToDisplayName()}", $"Lý do: {ChangeLogText.Quote(draft.RelationReason, 500)}", .. PersonalFields.Select(f => $"{f}: đã đổi")]);
            return await SaveOkAsync(requestId, [draft], ct);
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-03-8, 9, 18: bill thuộc đơn của gốc (GATE-10), mọi giao dịch Revenue thành dòng (không gộp, không dòng tay), tổng gốc + điều chỉnh đã Issued + nháp ≥ 0. [Side-effect] MỘT giao dịch.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> EditAdjustment(EditEInvoiceAdjustmentCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => command.Id is null ? Reject(EInvoiceRules.CodeRequired, EInvoiceRules.MsgNotFound, "Id")
            : ValidateReason(command.Reason) ?? (Keys(command.Bills).Count == 0 ? Reject(EInvoiceRules.CodeNoAdjustmentBill, EInvoiceRules.MsgNoAdjustmentBill, "Bills") : null), async (requestId, timeout) =>
        {
            // Khoá hàng hoá đơn TRƯỚC khi đọc (cùng nếp DeleteDraft / Sign): Sign chạy song song không được ghi đè bản sửa.
            await _rowLock.LockInvoicesAsync([command.Id!.Value], timeout, ct);
            var invoice = await LoadTrackedAsync(command.Id!.Value, ct);
            if (invoice.Status != EInvoiceStatus.Draft || Stamp(invoice) != command.ExpectedStamp)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            if (invoice.RelationType != (byte)EInvoiceRelationType.Adjustment || invoice.RelatedInvoiceId is not { } originalId)
                return Reject(EInvoiceRules.CodeNotRelation, EInvoiceRules.MsgNotAdjustment);
            var day = await _timeSystem.GetAsync(ct) ?? throw new EInvoiceAbortException("NO_SYSTEM_DATE", EInvoiceRules.MsgNoSystemDate);
            if (AgreementDateIssue(command.AgreementDate, day.Date) is { } dateIssue)
                return dateIssue;
            var allowedReservations = (await _invoiceBills.GetAllAsync(x => x.EInvoiceId == originalId, ct)).Select(x => x.ReservationId).ToHashSet();
            var keys = Keys(command.Bills);
            if (keys.Any(x => !allowedReservations.Contains(x.ReservationId)))
                return Reject(EInvoiceRules.CodeNotRelation, "Bill điều chỉnh phải thuộc các đơn của hoá đơn gốc");
            var content = await BuildContentAsync(keys, merge: false, groupRoom: false, [invoice.Id], ct);
            var settings = await SettingsAsync(ct);
            if (content.HasBlock)
                return RejectIssues(content.Issues);
            if (content.Lines.Count == 0)
                return Reject(EInvoiceRules.CodeNoAdjustmentBill, EInvoiceRules.MsgNoAdjustmentBill);
            if (content.Lines.Count > settings.MaxLinesPerInvoice)
                return Reject(EInvoiceRules.CodeLinesOverLimit, EInvoiceRules.MsgOverLimit(content.Lines.Count, content.OrderCount, 1));
            var original = (await _invoices.GetByIdAsync(originalId, cancellationToken: ct))!;
            var issuedAdjustments = await _invoices.SumAsync(x => x.RelatedInvoiceId == originalId && x.RelationType == (byte)EInvoiceRelationType.Adjustment && x.Id != invoice.Id
                && (x.Status == EInvoiceStatus.Issued || x.Status == EInvoiceStatus.Adjusted), x => x.TotalAmount, ct);
            if (original.TotalAmount + issuedAdjustments + content.Total < 0)
                return Reject(EInvoiceRules.CodeTotalAfterAdjustNegative, EInvoiceRules.MsgTotalAfterAdjustNegative);
            if (Math.Abs(content.Total) > EInvoiceRules.MaxTotalAmount)
                return Reject(EInvoiceRules.CodeTotalInvalid, EInvoiceRules.MsgTotalTooLarge);

            // Cảnh báo thuế suất khác dòng gốc (R-09-03-9) — dòng có giao dịch trỏ ReferentId tới giao dịch thuộc gốc.
            var warnings = content.Issues.Where(x => x.Level == EInvoiceIssueLevel.Warn).ToList();
            var originalItems = await _items.GetAllAsync(x => x.EInvoiceId == originalId, ct);
            var originalSources = await _itemSources.GetAllAsync(x => x.EInvoiceId == originalId, ct);
            var originalTypes = originalItems.Where(x => x.TransactionId is not null).Select(x => (Id: x.TransactionId!.Value, x.TaxRateType))
                .Concat(originalSources.Join(originalItems, s => s.EInvoiceItemId, i => i.Id, (s, i) => (Id: s.TransactionId, i.TaxRateType)))
                .GroupBy(x => x.Id).ToDictionary(x => x.Key, x => x.First().TaxRateType);
            var referents = content.Bills.SelectMany(x => x.Revenue).Where(x => x.ReferentId is not null).ToDictionary(x => x.Id, x => x.ReferentId!.Value);
            foreach (var line in content.Lines.Where(x => x.TransactionId is { } t && referents.TryGetValue(t, out var r) && originalTypes.TryGetValue(r, out var o) && o != x.TaxRateType))
                warnings.Add(Issue(EInvoiceRules.CodeAdjustTaxDiffers, $"{EInvoiceRules.MsgAdjustTaxDiffers} (dòng {line.LineNo})", EInvoiceIssueLevel.Warn));

            var oldReason = invoice.RelationReason;
            var oldTotal = invoice.TotalAmount;
            invoice.RelationReason = command.Reason!.Trim();
            invoice.RelationAgreementRef = Clean(command.AgreementRef);
            invoice.RelationAgreementDate = command.AgreementDate is { } d ? DateOnly.FromDateTime(d) : null;
            ApplyTotals(invoice, content.Lines);
            Touch(invoice);
            await WriteContentAsync(invoice, content.Lines, keys, ct);
            var logLines = new List<string> { $"Bill điều chỉnh: {keys.Count}; dòng: {content.Lines.Count}", $"Tổng tiền: {FolioRules.FormatMoney(oldTotal)} → {FolioRules.FormatMoney(invoice.TotalAmount)}" };
            if (!string.Equals(oldReason, invoice.RelationReason, StringComparison.Ordinal))
                logLines.Add($"Lý do: {ChangeLogText.Quote(oldReason, 500)} → {ChangeLogText.Quote(invoice.RelationReason, 500)}");
            await WriteLogAsync(invoice.Id, $"EditInvoiceAdjustment: sửa nháp điều chỉnh số {invoice.Id}", logLines);
            return await SaveOkAsync(requestId, [invoice], ct, warnings);
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K42 — R-09-03-5, 15…18, 22: không có quan hệ Draft / Signed; bộ chuyển đổi có Huỷ ⇒ gọi (log Cancel; quá hạn ⇒ tra cứu); không có ⇒ ghi nhận tay khi tick. [Side-effect] TX-15 Cancelled + mở khoá mọi bill.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> CancelIssued(CancelIssuedEInvoiceCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => ValidateReason(command.Reason), async (requestId, timeout) =>
        {
            var id = command.Id!.Value;
            var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct) ?? throw new EInvoiceAbortException(EInvoiceRules.CodeNotFound, EInvoiceRules.MsgNotFound);
            if (invoice.Status != EInvoiceStatus.Issued)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            if (await _invoices.AnyAsync(x => x.RelatedInvoiceId == id && (x.Status == EInvoiceStatus.Draft || x.Status == EInvoiceStatus.Signed), ct))
                return Reject(EInvoiceRules.CodeRelationOpenBlocksCancel, EInvoiceRules.MsgRelationOpenBlocksCancel);
            var day = await _timeSystem.GetAsync(ct) ?? throw new EInvoiceAbortException("NO_SYSTEM_DATE", EInvoiceRules.MsgNoSystemDate);
            if (AgreementDateIssue(command.AgreementDate, day.Date) is { } dateIssue)
                return dateIssue;
            var reason = command.Reason!.Trim();
            var (config, adapter, _) = await SnapshotAdapterAsync(invoice, ct);
            var manual = adapter is null || !adapter.Capabilities.SupportsCancel;
            if (manual)
            {
                if (command.ManualCancelConfirmed != true)
                    return Reject(EInvoiceRules.CodeManualCancelNotConfirmed, EInvoiceRules.MsgManualCancelNotConfirmed);
                reason = EInvoiceRules.AppendNote(reason, EInvoiceRules.ManualCancelNote);
            }
            else
            {
                if (adapter!.Capabilities.RequiresAgreementDocument && string.IsNullOrWhiteSpace(command.AgreementRef) && command.AgreementDate is null)
                    return Reject(EInvoiceRules.CodeAgreementRequiredByProvider, EInvoiceRules.MsgAgreementRequired(config!.ProviderCode));
                var context = await AdapterContextAsync(config!, ct);
                var document = await DocumentAsync(invoice, ct);
                var result = await CallAndLogAsync(invoice, EInvoiceProviderLogAction.Cancel, null, () => adapter.CancelAsync(context, document, reason, ct), ct);
                if (result.Outcome == EInvoiceAdapterOutcome.Rejected)
                    return Reject(EInvoiceRules.CodeProviderRejected, EInvoiceRules.Shorten(result.Message) is { Length: > 0 } m ? m : "Nhà cung cấp từ chối huỷ hoá đơn");
                if (result.Outcome == EInvoiceAdapterOutcome.Unknown)
                {
                    var cancelledThere = false;
                    if (adapter.Capabilities.SupportsQuery)
                    {
                        var query = await QueryAsync(invoice, config!, adapter, ct);
                        cancelledThere = query.Outcome == EInvoiceAdapterOutcome.Success && query.QueryState == EInvoiceQueryState.Cancelled;
                    }
                    if (!cancelledThere)
                        return Reject(EInvoiceRules.CodeProviderUnknown, "Chưa biết kết quả huỷ ở nhà cung cấp, hãy thử lại sau");
                }
            }
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var reservationIds = (await _invoiceBills.GetAllAsync(x => x.EInvoiceId == id, ct)).Select(x => x.ReservationId).ToList();
                await BeginTx15Async(reservationIds, [], [id], null, timeout, ct);
                var tracked = await LoadTrackedAsync(id, ct);
                if (tracked.Status != EInvoiceStatus.Issued)
                    throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
                // Kiểm lại DƯỚI khoá TX-15 (lessons #26; review vòng 1 mục 6): nháp quan hệ mở ra giữa lúc kiểm đầu và lúc ghi ⇒ chặn.
                if (await _invoices.AnyAsync(x => x.RelatedInvoiceId == id && (x.Status == EInvoiceStatus.Draft || x.Status == EInvoiceStatus.Signed), ct))
                    return Reject(EInvoiceRules.CodeRelationOpenBlocksCancel, EInvoiceRules.MsgRelationOpenBlocksCancel);
                await ReleaseBillsAsync(tracked, returnToOriginal: false, ct);
                tracked.Status = EInvoiceStatus.Cancelled;
                tracked.CancelledAt = AppClock.Now;
                tracked.CancelledBy = _currentUser.UserId;
                tracked.CancelReason = reason;
                if (!string.IsNullOrWhiteSpace(command.AgreementRef) || command.AgreementDate is not null)
                {
                    tracked.RelationAgreementRef = Clean(command.AgreementRef);
                    tracked.RelationAgreementDate = command.AgreementDate is { } d ? DateOnly.FromDateTime(d) : null;
                }
                Touch(tracked);
                var lines = new List<string> { $"Trạng thái: {EInvoiceStatus.Issued.ToDisplayName()} → {EInvoiceStatus.Cancelled.ToDisplayName()}", $"Lý do huỷ: {ChangeLogText.Quote(reason, 500)}" };
                if (manual)
                    lines.Add("Ghi nhận tay: đã huỷ trên cổng nhà cung cấp");
                await WriteLogAsync(id, $"{EInvoiceRules.ActionCancelIssued}: huỷ hoá đơn đã phát hành {tracked.InvoiceNumber} (mã {id})", lines);
                return await SaveOkAsync(requestId, [tracked], ct);
            }, IsolationLevel.ReadCommitted, ct);
        }, ct, inTransaction: false);

    /// <summary>Ngày văn bản thoả thuận không sau ngày hệ thống (R-09-03-18; máy chủ kiểm).</summary>
    private static APIResponse<EInvoiceWriteResultDTO>? AgreementDateIssue(DateTime? agreementDate, DateTime systemDate)
        => agreementDate is { } d && d.Date > systemDate.Date ? Reject(EInvoiceRules.CodeAgreementDateInvalid, EInvoiceRules.MsgAgreementDateInvalid, "AgreementDate") : null;
}

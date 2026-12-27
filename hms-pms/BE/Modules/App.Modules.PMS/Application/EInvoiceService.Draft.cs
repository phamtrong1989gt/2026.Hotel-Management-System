using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class EInvoiceService
{
    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-9…18, 26, 27, 30, 32 (CHỈ ĐỌC). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<EInvoiceDraftPreviewDTO>> PrepareDraft(EInvoicePrepareDraftCommand command, CancellationToken ct = default)
    {
        try
        {
            var keys = Keys(command.Bills);
            if (keys.Count == 0)
                return APIResponseWith<EInvoiceDraftPreviewDTO>.WithMessage(false, EInvoiceRules.MsgNoBill);
            var ignore = new List<int>();
            if (command.EditingInvoiceId is { } editingId)
            {
                var editing = await _invoices.GetByIdAsync(editingId, cancellationToken: ct);
                if (editing is not null)
                {
                    ignore.Add(editing.Id);
                    if (editing.RelationType == (byte)EInvoiceRelationType.Replacement && editing.RelatedInvoiceId is { } originalId)
                        ignore.Add(originalId);
                }
            }
            var settings = await SettingsAsync(ct);
            var merge = command.LinesMerged == true;
            var groupRoom = command.RoomNightsGrouped ?? true;
            var content = await BuildContentAsync(keys, merge, groupRoom, ignore, ct);
            var dto = new EInvoiceDraftPreviewDTO
            {
                RoomNightsGrouped = groupRoom,
                Lines = content.Lines.Select(ToLineDto).ToList(),
                TaxSummaries = EInvoiceLineBuilder.Summarize(content.Lines).Select(x => new EInvoiceTaxSummaryDTO { TaxRateType = x.TaxRateType, TotalAmountBeforeTax = x.BeforeTax, TotalTaxAmount = x.Tax }).ToList(),
                Bills = content.Bills.Select(EInvoiceBillReader.ToDto).ToList(),
                TotalAmountBeforeTax = content.TotalBeforeTax,
                TotalTaxAmount = content.TotalTax,
                TotalAmount = content.Total,
                AmountInWords = EInvoiceMath.AmountInWords(content.Total),
                OrderCount = content.OrderCount,
                Issues = content.Issues.Take(EInvoiceRules.MaxIssueLines).ToList(),
            };
            if (TotalIssue(content.Total, allowNonPositive: false) is { } totalIssue && content.Lines.Count > 0)
                dto.Issues.Add(totalIssue);
            if (content.Lines.Count > settings.MaxLinesPerInvoice || content.OrderCount > settings.MaxOrdersPerInvoice)
            {
                dto.OverLimit = true;
                var (groups, oversized) = EInvoiceLineBuilder.SplitByLimit(content.Rows, merge, settings.MaxLinesPerInvoice, settings.MaxOrdersPerInvoice, groupRoom);
                dto.GroupCount = groups.Count;
                if (oversized is { } big)
                {
                    var bill = content.Bills.First(x => x.Key == big.Bill);
                    dto.Issues.Add(Issue(EInvoiceRules.CodeLinesOverLimit, EInvoiceRules.MsgBillOverLines(bill.Name, big.Lines, settings.MaxLinesPerInvoice), EInvoiceIssueLevel.Block));
                }
            }
            else
            {
                dto.GroupCount = 1;
            }
            if (command.EditingInvoiceId is null)
            {
                dto.Buyer = await PrefillBuyerAsync(content.Bills, ct);
                dto.PaymentMethod = await _bills.PaymentMethodAsync(keys, ct);
            }
            return APIResponseWith<EInvoiceDraftPreviewDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceDraftPreviewDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K37 — R-09-01-1, 9, 10, 16, 19…36, 51…54. [Side-effect] MỘT giao dịch: k hoá đơn Draft + dòng + nguồn + bill + tổng hợp thuế + nhật ký + CommandRequest(OK).</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> CreateDraft(CreateEInvoiceDraftCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => ValidateDraftInput(command.Bills, command.Buyer, command.InvoiceType, command.HasTaxAuthorityCode, command.PaymentMethod, command.LinesMerged), async (requestId, timeout) =>
        {
            var keys = Keys(command.Bills);
            var merge = command.LinesMerged == true;
            var groupRoom = command.RoomNightsGrouped ?? true;
            var settings = await SettingsAsync(ct);
            var day = await _timeSystem.GetAsync(ct) ?? throw new EInvoiceAbortException("NO_SYSTEM_DATE", EInvoiceRules.MsgNoSystemDate);
            var content = await BuildContentAsync(keys, merge, groupRoom, [], ct);
            var (buyer, buyerIssues) = await ValidateBuyerAsync(command.Buyer!, lockCustomer: command.Buyer!.SourceType == EInvoiceBuyerSourceType.Customer, timeout, ct);
            var issues = content.Issues.Concat(buyerIssues).ToList();
            if (issues.Any(x => x.Level == EInvoiceIssueLevel.Block))
                return RejectIssues(issues);

            // Điều chỉnh tay (quyết định #39): dòng của người dùng phải khớp tổng nguồn; không tách nhiều nháp.
            var adjusted = false;
            var adjustLog = new List<string>();
            if (command.ManualAdjusted == true)
            {
                var inputs = command.Lines is { Count: > 0 } ? command.Lines : content.Lines.Select(EInvoiceLineAdjuster.ToInput).ToList();
                var result = EInvoiceLineAdjuster.Apply(content.Lines, content.Lines, inputs, settings.MaxLinesPerInvoice);
                if (result.Issues.Count > 0)
                    return RejectIssues(result.Issues);
                if (result.Log.Count > 0)
                {
                    adjusted = true;
                    adjustLog = result.Log;
                    content.Lines = result.Lines;
                    if (content.OrderCount > settings.MaxOrdersPerInvoice)
                        return Reject(EInvoiceRules.CodeLinesOverLimit, EInvoiceRules.MsgOverLimit(content.Lines.Count, content.OrderCount, 1));
                }
            }

            List<List<EInvoiceBillKey>> groups = [keys];
            if (!adjusted && (content.Lines.Count > settings.MaxLinesPerInvoice || content.OrderCount > settings.MaxOrdersPerInvoice))
            {
                var (split, oversized) = EInvoiceLineBuilder.SplitByLimit(content.Rows, merge, settings.MaxLinesPerInvoice, settings.MaxOrdersPerInvoice, groupRoom);
                if (oversized is { } big)
                {
                    var bill = content.Bills.First(x => x.Key == big.Bill);
                    return Reject(EInvoiceRules.CodeLinesOverLimit, EInvoiceRules.MsgBillOverLines(bill.Name, big.Lines, settings.MaxLinesPerInvoice));
                }
                if (command.SplitWhenOverLimit != true)
                    return Reject(EInvoiceRules.CodeLinesOverLimit, EInvoiceRules.MsgOverLimit(content.Lines.Count, content.OrderCount, split.Count), groupCount: split.Count);
                groups = split;
            }

            // R-09-01-10: k nháp ghi trong MỘT giao dịch — dựng + kiểm tổng MỌI nhóm TRƯỚC lần ghi đầu (một nhóm lỗi ⇒ không ghi nháp nào).
            var planned = adjusted
                ? [(Group: keys, Lines: content.Lines)]
                : groups.Select(g => (Group: g, Lines: EInvoiceLineBuilder.Build(content.Rows.Where(x => g.Contains(x.Bill)), merge, groupRoom))).ToList();
            foreach (var (_, groupLines) in planned)
            {
                if (TotalIssue(groupLines.Sum(x => x.AmountBeforeTax + x.TaxAmount), allowNonPositive: false) is { } bad)
                    return Reject(bad.Code, bad.Message);
            }

            var created = new List<EInvoice>();
            foreach (var (group, lines) in planned)
            {
                var invoice = new EInvoice
                {
                    InvoiceType = (byte)command.InvoiceType!.Value,
                    HasTaxAuthorityCode = command.HasTaxAuthorityCode!.Value,
                    InvoiceDate = day.Date,
                    Status = EInvoiceStatus.Draft,
                    PaymentMethod = (byte)command.PaymentMethod!.Value,
                    LinesMerged = merge,
                    RoomNightsGrouped = groupRoom,
                    LinesAdjusted = adjusted,
                    CreatedDate = AppClock.Now,
                    CreatedUser = _currentUser.UserId,
                };
                ApplyBuyer(invoice, buyer);
                ApplyTotals(invoice, lines);
                await _invoices.AddAsync(invoice, ct);   // HotelId do repository có phạm vi đóng dấu (A-83)
                await _invoices.SaveChangesAsync(ct);
                await WriteContentAsync(invoice, lines, group, ct);
                await WriteLogAsync(invoice.Id, $"{EInvoiceRules.ActionCreateDraft}: lập hoá đơn nháp số {invoice.Id} ({group.Count} bill, {lines.Count} dòng)",
                    [$"Trạng thái: {ChangeLogText.Empty} → {EInvoiceStatus.Draft.ToDisplayName()}", .. PersonalFields.Select(f => $"{f}: đã đổi"), $"Kiểu người mua: {KindText(invoice.BuyerKind)}", .. adjustLog]);
                created.Add(invoice);
            }
            return await SaveOkAsync(requestId, created, ct, issues.Where(x => x.Level == EInvoiceIssueLevel.Warn).ToList());
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-38 (+ nháp thay thế R-09-03-11). [Side-effect] MỘT giao dịch; nhật ký mỗi trường đổi.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> EditDraft(EditEInvoiceDraftCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => command.Id is null || command.ExpectedStamp is null ? Reject(EInvoiceRules.CodeRequired, EInvoiceRules.MsgNotFound, "Id")
            : ValidateDraftInput(command.Bills, command.Buyer, command.InvoiceType, command.HasTaxAuthorityCode, command.PaymentMethod, command.LinesMerged), async (requestId, timeout) =>
        {
            // Khoá hàng hoá đơn TRƯỚC khi đọc (cùng nếp DeleteDraft / Sign: Sign chạy song song không được ghi đè bản sửa, và ngược lại).
            await _rowLock.LockInvoicesAsync([command.Id!.Value], timeout, ct);
            var invoice = await LoadTrackedAsync(command.Id!.Value, ct);
            if (invoice.Status != EInvoiceStatus.Draft || Stamp(invoice) != command.ExpectedStamp)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            if (invoice.RelationType == (byte)EInvoiceRelationType.Adjustment)
                return Reject(EInvoiceRules.CodeNotRelation, "Nháp điều chỉnh sửa ở hộp Sửa nháp điều chỉnh");
            // Bật điều chỉnh tay mà không gửi dòng nào: từ chối, không lặng lẽ dùng lại dòng cũ.
            if (command.ManualAdjusted == true && command.Lines is not { Count: > 0 })
                return Reject(EInvoiceRules.CodeLineInvalid, EInvoiceRules.MsgNoLines, "Lines");

            var isReplacement = invoice.RelationType == (byte)EInvoiceRelationType.Replacement;
            var ignore = new List<int> { invoice.Id };
            if (isReplacement && invoice.RelatedInvoiceId is { } originalId)
                ignore.Add(originalId);
            var keys = Keys(command.Bills);
            var merge = command.LinesMerged == true;
            var groupRoom = command.RoomNightsGrouped ?? invoice.RoomNightsGrouped;
            var manual = command.ManualAdjusted ?? invoice.LinesAdjusted;
            var settings = await SettingsAsync(ct);
            var oldBills = Keys(await _invoiceBills.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct));
            // Quyết định #39: đã điều chỉnh tay mà chưa bỏ điều chỉnh thì khoá đổi bill, gom, gộp.
            if (manual && invoice.LinesAdjusted && (merge != invoice.LinesMerged || groupRoom != invoice.RoomNightsGrouped || !oldBills.ToHashSet().SetEquals(keys)))
                return Reject(EInvoiceRules.CodeLinesAdjustedLocked, EInvoiceRules.MsgLinesAdjustedLocked, "Lines");
            var content = await BuildContentAsync(keys, merge, groupRoom, ignore, ct);
            var (buyer, buyerIssues) = await ValidateBuyerAsync(command.Buyer!, lockCustomer: command.Buyer!.SourceType == EInvoiceBuyerSourceType.Customer, timeout, ct);
            var issues = content.Issues.Concat(buyerIssues).ToList();
            if (TotalIssue(content.Total, allowNonPositive: false) is { } totalIssue)
                issues.Add(totalIssue);
            if (issues.Any(x => x.Level == EInvoiceIssueLevel.Block))
                return RejectIssues(issues);
            var oldItems = await _items.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct);
            var lineLog = new List<string>();
            var adjusted = false;
            if (manual)
            {
                var previous = invoice.LinesAdjusted
                    ? StoredLines(oldItems, await _itemSources.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct))
                    : content.Lines;
                var inputs = command.ManualAdjusted == true ? command.Lines! : previous.Select(EInvoiceLineAdjuster.ToInput).ToList();
                var result = EInvoiceLineAdjuster.Apply(previous, content.Lines, inputs, settings.MaxLinesPerInvoice);
                if (result.Issues.Count > 0)
                    return RejectIssues(result.Issues);
                adjusted = invoice.LinesAdjusted || result.Log.Count > 0;
                if (adjusted)
                {
                    content.Lines = result.Lines;
                    lineLog.AddRange(result.Log);
                    if (content.OrderCount > settings.MaxOrdersPerInvoice)
                        return Reject(EInvoiceRules.CodeLinesOverLimit, EInvoiceRules.MsgOverLimit(content.Lines.Count, content.OrderCount, 1));
                }
            }
            if (!adjusted && (content.Lines.Count > settings.MaxLinesPerInvoice || content.OrderCount > settings.MaxOrdersPerInvoice))
            {
                return isReplacement
                    ? Reject(EInvoiceRules.CodeReplacementOverLimit, EInvoiceRules.MsgReplacementOverLimit(content.Lines.Count > settings.MaxLinesPerInvoice ? settings.MaxLinesPerInvoice : settings.MaxOrdersPerInvoice))
                    : Reject(EInvoiceRules.CodeLinesOverLimit, EInvoiceRules.MsgOverLimit(content.Lines.Count, content.OrderCount, EInvoiceLineBuilder.SplitByLimit(content.Rows, merge, settings.MaxLinesPerInvoice, settings.MaxOrdersPerInvoice, groupRoom).Groups.Count));
            }

            // Sửa tay Mô tả / Mã hàng / Đơn vị tính chỉ áp khi KHÔNG đổi gộp dòng và bill (đổi thì dựng lại dòng, bỏ sửa tay — R-09-01-38).
            var reverted = !adjusted && invoice.LinesAdjusted;
            var structureChanged = reverted || merge != invoice.LinesMerged || groupRoom != invoice.RoomNightsGrouped || !oldBills.ToHashSet().SetEquals(keys) || oldItems.Count != content.Lines.Count;
            if (adjusted)
            {
                // dòng và nhật ký đã do điều chỉnh tay dựng.
            }
            else if (!structureChanged)
            {
                var edits = (command.Lines ?? []).Where(x => x.LineNo is not null).GroupBy(x => x.LineNo!.Value).ToDictionary(x => x.Key, x => x.Last());
                var previous = oldItems.ToDictionary(x => x.LineNo);
                foreach (var line in content.Lines)
                {
                    if (previous.TryGetValue(line.LineNo, out var old))
                    {
                        line.Description = old.Description;
                        line.ItemCode = old.ItemCode;
                        line.Unit = old.Unit;
                    }
                    if (!edits.TryGetValue(line.LineNo, out var edit))
                        continue;
                    var description = edit.Description?.Trim();
                    var itemCode = string.IsNullOrWhiteSpace(edit.ItemCode) ? null : edit.ItemCode.Trim();
                    var unit = edit.Unit?.Trim();
                    if (!string.IsNullOrEmpty(description) && description != line.Description)
                    {
                        lineLog.Add($"Dòng {line.LineNo} - Mô tả: {ChangeLogText.Quote(line.Description, 200)} → {ChangeLogText.Quote(description, 200)}");
                        line.Description = description;
                    }
                    if (itemCode != line.ItemCode)
                    {
                        lineLog.Add($"Dòng {line.LineNo} - Mã hàng: {ChangeLogText.Quote(line.ItemCode, 50)} → {ChangeLogText.Quote(itemCode, 50)}");
                        line.ItemCode = itemCode;
                    }
                    if (!string.IsNullOrEmpty(unit) && unit != line.Unit)
                    {
                        lineLog.Add($"Dòng {line.LineNo} - Đơn vị tính: {ChangeLogText.Quote(line.Unit, 50)} → {ChangeLogText.Quote(unit, 50)}");
                        line.Unit = unit;
                    }
                }
            }
            else
            {
                lineLog.Add($"Số bill: {oldBills.Count} → {keys.Count}; dòng dựng lại: {oldItems.Count} → {content.Lines.Count}");
            }
            if (reverted)
                lineLog.Add("Bỏ điều chỉnh: dòng dựng lại từ bill");

            var before = BuyerSnapshot(invoice);
            ApplyBuyer(invoice, buyer);
            invoice.InvoiceType = (byte)command.InvoiceType!.Value;
            invoice.HasTaxAuthorityCode = command.HasTaxAuthorityCode!.Value;
            invoice.PaymentMethod = (byte)command.PaymentMethod!.Value;
            invoice.LinesMerged = merge;
            invoice.RoomNightsGrouped = groupRoom;
            invoice.LinesAdjusted = adjusted;
            var oldTotal = invoice.TotalAmount;
            ApplyTotals(invoice, content.Lines);
            var clearedRecheck = invoice.NeedsRecheck;
            invoice.NeedsRecheck = false;   // R-09-01-38: mọi kiểm tra đã đạt (vướng Chặn đã dừng ở trên)
            Touch(invoice);
            await WriteContentAsync(invoice, content.Lines, keys, ct);

            var logLines = BuyerChangeLines(before, invoice);
            if (before.InvoiceType != invoice.InvoiceType)
                logLines.Add($"Loại hoá đơn: {((EInvoiceType)before.InvoiceType).ToDisplayName()} → {((EInvoiceType)invoice.InvoiceType).ToDisplayName()}");
            if (before.HasTaxAuthorityCode != invoice.HasTaxAuthorityCode)
                logLines.Add($"Có mã của cơ quan thuế: {ChangeLogText.FlagText(before.HasTaxAuthorityCode, "Có", "Không")} → {ChangeLogText.FlagText(invoice.HasTaxAuthorityCode, "Có", "Không")}");
            if (before.PaymentMethod != invoice.PaymentMethod)
                logLines.Add($"Hình thức thanh toán: {((EPaymentMethodType)before.PaymentMethod).ToDisplayName()} → {((EPaymentMethodType)invoice.PaymentMethod).ToDisplayName()}");
            if (before.LinesMerged != invoice.LinesMerged)
                logLines.Add($"Gộp dòng: {ChangeLogText.FlagText(before.LinesMerged, "Có", "Không")} → {ChangeLogText.FlagText(invoice.LinesMerged, "Có", "Không")}");
            if (before.RoomNightsGrouped != invoice.RoomNightsGrouped)
                logLines.Add($"Gom tiền phòng: {ChangeLogText.FlagText(before.RoomNightsGrouped, "Có", "Không")} → {ChangeLogText.FlagText(invoice.RoomNightsGrouped, "Có", "Không")}");
            if (before.LinesAdjusted != invoice.LinesAdjusted)
                logLines.Add($"Đã điều chỉnh dòng: {ChangeLogText.FlagText(before.LinesAdjusted, "Có", "Không")} → {ChangeLogText.FlagText(invoice.LinesAdjusted, "Có", "Không")}");
            if (oldTotal != invoice.TotalAmount)
                logLines.Add($"Tổng tiền: {FolioRules.FormatMoney(oldTotal)} → {FolioRules.FormatMoney(invoice.TotalAmount)}");
            if (clearedRecheck)
                logLines.Add("Cần kiểm lại: Có → Không");
            logLines.AddRange(lineLog);
            await WriteLogAsync(invoice.Id, $"EditInvoiceDraft: sửa hoá đơn nháp số {invoice.Id}", logLines);
            return await SaveOkAsync(requestId, [invoice], ct, issues.Where(x => x.Level == EInvoiceIssueLevel.Warn).ToList());
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K38 — R-09-01-39: chỉ Draft (một Id đã ký ⇒ ERR-STATE, không xoá gì); xoá CỨNG hoá đơn + mọi dòng con trong MỘT giao dịch. [Side-effect] Nhật ký DeleteInvoiceDraft mỗi nháp.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> DeleteDraft(DeleteEInvoiceDraftCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () =>
        {
            var count = command.Ids?.Distinct().Count() ?? 0;
            return count is < 1 or > EInvoiceRules.MaxDeleteIds ? Reject(EInvoiceRules.CodeRequired, EInvoiceRules.MsgDeleteIds, "Ids") : null;
        }, async (requestId, timeout) =>
        {
            var ids = command.Ids!.Distinct().Order().ToList();
            await _rowLock.LockInvoicesAsync(ids, timeout, ct);
            var deleted = new List<EInvoice>();
            foreach (var id in ids)
            {
                var invoice = await LoadTrackedAsync(id, ct);
                if (invoice.Status != EInvoiceStatus.Draft)
                    throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
                foreach (var row in await _itemSources.SearchAsync(false, x => x.EInvoiceId == id, cancellationToken: ct))
                    _itemSources.Delete(row);
                foreach (var row in await _items.SearchAsync(false, x => x.EInvoiceId == id, cancellationToken: ct))
                    _items.Delete(row);
                foreach (var row in await _invoiceBills.SearchAsync(false, x => x.EInvoiceId == id, cancellationToken: ct))
                    _invoiceBills.Delete(row);
                foreach (var row in await _taxSummaries.SearchAsync(false, x => x.EInvoiceId == id, cancellationToken: ct))
                    _taxSummaries.Delete(row);
                _invoices.Delete(invoice);
                await WriteLogAsync(id, $"{EInvoiceRules.ActionDeleteDraft}: xoá hoá đơn nháp số {id}", [$"Trạng thái: {EInvoiceStatus.Draft.ToDisplayName()} → (đã xoá)"]);
                deleted.Add(invoice);
            }
            return await SaveOkAsync(requestId, deleted, ct);
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-40: mọi kiểm của bước Ký (kiểm theo khả năng chỉ cảnh báo khi chưa có cấu hình); KHÔNG đổi dữ liệu trừ xoá NeedsRecheck. [Side-effect] Có thể ghi cờ + một dòng nhật ký.</remarks>
    public async Task<APIResponse<EInvoiceValidationDTO>> Validate(EInvoiceValidateCommand command, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        try
        {
            if (CommandRequestGuard.ValidateRequestId<EInvoiceValidationDTO>(requestId) is { } shape)
                return shape;
            var id = command.Id ?? 0;
            var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct);
            if (invoice is null)
                return APIResponseWith<EInvoiceValidationDTO>.WithMessage(false, EInvoiceRules.MsgNotFound);
            var issues = await SignIssuesAsync(invoice, strictProvider: false, ct);
            var dto = new EInvoiceValidationDTO { Issues = issues.Take(EInvoiceRules.MaxIssueLines).ToList(), HasBlock = issues.Any(x => x.Level == EInvoiceIssueLevel.Block) };
            if (!dto.HasBlock && invoice.NeedsRecheck && invoice.Status == EInvoiceStatus.Draft
                && await _guard.ReplayAsync<EInvoiceValidationDTO>(requestId, EInvoiceRules.MsgStateChanged, null, ct) is null)   // cùng RequestId đã xoá cờ ⇒ không ghi lần hai
            {
                dto.RecheckCleared = await _transaction.ExecuteInTransactionAsync(async () =>
                {
                    var tracked = await LoadTrackedAsync(id, ct);
                    if (tracked.Status != EInvoiceStatus.Draft || !tracked.NeedsRecheck)
                        return false;   // cờ đã được xoá / nháp đã đổi trạng thái giữa lúc kiểm ⇒ không ghi ⇒ RecheckCleared false (review vòng 2 mục 7)
                    tracked.NeedsRecheck = false;
                    Touch(tracked);
                    await WriteLogAsync(id, $"ValidateInvoiceDraft: kiểm tra hoá đơn nháp số {id}", ["Cần kiểm lại: Có → Không"]);
                    await _invoices.SaveChangesAsync(ct);
                    await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(new EInvoiceValidationDTO { ResultCode = CommandRequestGuard.CodeOk, RecheckCleared = true }), ct);
                    return true;
                }, System.Data.IsolationLevel.ReadCommitted, ct);
            }
            dto.ResultCode = CommandRequestGuard.CodeOk;
            return APIResponseWith<EInvoiceValidationDTO>.StatusOk(dto);
        }
        catch (EInvoiceAbortException ex) { return APIResponseWith<EInvoiceValidationDTO>.WithMessage(false, ex.Message); }
        catch (Exception ex) when (ex is Domain.HotelScope.HotelAccessDeniedException or Domain.HotelScope.HotelReferenceNotFoundException)
        {
            return APIResponseWith<EInvoiceValidationDTO>.WithMessage(false, EInvoiceRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceValidationDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-23 (VW-18, hành động thường, không lý do). [Side-effect] MỘT dòng nhật ký xem hồ sơ khi trả số (A-237); số giấy tờ không vào nhật ký / log ứng dụng.</remarks>
    public async Task<APIResponse<EInvoiceIdCardDTO>> LoadIdCard(EInvoiceIdCardQuery query, CancellationToken ct = default)
    {
        try
        {
            var customer = query.CustomerId is { } cid ? await _customers.GetByIdAsync(cid, cancellationToken: ct) : null;
            if (customer is null)
                return APIResponseWith<EInvoiceIdCardDTO>.WithMessage(false, EInvoiceRules.MsgBuyerNotFound);
            var dto = new EInvoiceIdCardDTO();
            var card = customer.IsAnonymized ? null : customer.IdentificationCard?.Trim();
            if (string.IsNullOrEmpty(card))
            {
                dto.Message = "Khách không có số giấy tờ";
                return APIResponseWith<EInvoiceIdCardDTO>.StatusOk(dto);
            }
            if (card.Length > 20)
                return APIResponseWith<EInvoiceIdCardDTO>.WithMessage(false, EInvoiceRules.MsgCustomerIdTooLong);
            await LogCustomerViewAsync(customer.Id);
            dto.IdCard = card;
            dto.IdType = customer.IdentificationType switch
            {
                EIdentificationType.CitizenId or EIdentificationType.IdentityCard => EInvoiceBuyerIdType.CitizenId,
                EIdentificationType.Passport => EInvoiceBuyerIdType.Passport,
                _ => null,
            };
            dto.NationalityId = dto.IdType == EInvoiceBuyerIdType.Passport && customer.NationalityId > 0 ? customer.NationalityId : null;
            if (dto.IdType is null)
                dto.Message = "Loại giấy tờ của khách chưa có loại tương ứng trên hoá đơn, hãy chọn loại";
            else if (dto.IdType == EInvoiceBuyerIdType.CitizenId && card.Length > 12)
            {
                dto.IdType = null;
                dto.Message = "Số căn cước dài hơn 12 ký tự, hãy chọn lại loại giấy tờ";
            }
            return APIResponseWith<EInvoiceIdCardDTO>.StatusOk(dto);
        }
        catch (Domain.HotelScope.HotelAccessDeniedException) { return APIResponseWith<EInvoiceIdCardDTO>.WithMessage(false, EInvoiceRules.MsgBuyerHotelMismatch); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceIdCardDTO>(ex); }
    }

    /// <summary>Cùng loại nhật ký «xem hồ sơ» như Customer/GetById (R-03-03-20, A-237); ghi lỗi thì vẫn trả số.</summary>
    private async Task LogCustomerViewAsync(int id)
    {
        try
        {
            await _logService.AddLogAsync("Customer", id, $"ViewCustomer: xem số giấy tờ khách #{id} khi lập hoá đơn");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không ghi được nhật ký xem số giấy tờ khách {CustomerId}", id);
        }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-46…50: Draft thường, bộ chuyển đổi có PreviewDraft; vướng Chặn ⇒ không gọi, không log; ≤ 60 giây; PDF 1 B…10 MB. [Side-effect] MỘT dòng EInvoiceProviderLog Action 7; KHÔNG lưu file, KHÔNG đổi nháp.</remarks>
    public async Task<APIResponse<EInvoicePreviewFileDTO>> PreviewDraft(int id, CancellationToken ct = default)
    {
        try
        {
            var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct);
            if (invoice is null)
                return APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, EInvoiceRules.MsgNotFound);
            if (invoice.Status != EInvoiceStatus.Draft)
                return APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, EInvoiceRules.MsgStateChanged);
            if (invoice.RelatedInvoiceId is not null)
                return APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, EInvoiceRules.MsgPreviewRelation);
            var config = await ActiveConfigAsync(ct);
            var (adapter, problem) = ResolveAdapter(config);
            if (adapter is null)
                return APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, problem!.Message);
            if (!adapter.Capabilities.SupportsPreviewDraft)
                return APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, EInvoiceRules.MsgPreviewUnsupported(config!.ProviderCode));
            var issues = await SignIssuesAsync(invoice, strictProvider: true, ct);
            if (issues.Any(x => x.Level == EInvoiceIssueLevel.Block))
            {
                var blocked = APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, issues.First(x => x.Level == EInvoiceIssueLevel.Block).Message);
                blocked.Data = new EInvoicePreviewFileDTO { Issues = issues };
                return blocked;
            }

            // Ảnh chụp TẠM (R-09-01-47): bản đọc không theo dõi + cấu hình hiện hành + người bán; KHÔNG ghi vào nháp.
            var hotel = await CurrentHotelAsync(ct);
            invoice.TemplateNo = config!.TemplateNo;
            invoice.SeriesSymbol = config.SeriesSymbol;
            invoice.ProviderCode = config.ProviderCode;
            invoice.SellerName = string.IsNullOrWhiteSpace(hotel?.CompanyName) ? hotel?.Name : hotel.CompanyName;
            invoice.SellerTaxCode = hotel?.TaxCode;
            invoice.SellerAddress = hotel?.Address;
            invoice.LegalInvoiceDate = DateOnly.FromDateTime(AppClock.Now);
            var document = await DocumentAsync(invoice, ct);
            var context = await AdapterContextAsync(config, ct);
            var result = await CallAdapterAsync(() => adapter.PreviewDraftAsync(context, document, ct), ct);
            var file = result.Outcome == EInvoiceAdapterOutcome.Success ? result.File : null;
            var tooLarge = file is { Length: > EInvoiceRules.MaxPreviewBytes };
            var isPdf = file is { Length: > 4 } && file[0] == '%' && file[1] == 'P' && file[2] == 'D' && file[3] == 'F';
            var ok = result.Outcome == EInvoiceAdapterOutcome.Success && isPdf && !tooLarge;
            var summary = ok ? $"Thành công: {file!.Length} byte"
                : result.Outcome == EInvoiceAdapterOutcome.Rejected ? $"Từ chối: {result.Code} {EInvoiceRules.Shorten(result.Message)}"
                : tooLarge ? $"Từ chối: file {file!.Length} byte lớn hơn 10 MB" : "Chưa rõ kết quả";
            if (result.Called)
                await WriteProviderLogAsync(invoice.Id, EInvoiceProviderLogAction.PreviewDraft, null, null, null, summary, ok, ct);
            if (ok)
                return APIResponseWith<EInvoicePreviewFileDTO>.StatusOk(new EInvoicePreviewFileDTO { Content = file!, FileName = $"XemTruoc_Nhap{invoice.Id}.pdf" });
            var message = result.Outcome == EInvoiceAdapterOutcome.Rejected ? EInvoiceRules.Shorten(result.Message)
                : tooLarge ? EInvoiceRules.MsgPreviewTooLarge(config.ProviderCode) : EInvoiceRules.MsgPreviewUnknown;
            return APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, message);
        }
        catch (Exception ex) when (ex is Domain.HotelScope.HotelAccessDeniedException or Domain.HotelScope.HotelReferenceNotFoundException)
        {
            return APIResponseWith<EInvoicePreviewFileDTO>.WithMessage(false, EInvoiceRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoicePreviewFileDTO>(ex); }
    }

    /// <summary>
    /// Điền sẵn người mua khi lập MỚI (R-09-01-26 trước R-09-01-27): (0) mọi đơn OTA cùng một đối tác khác «Khách lẻ» ⇒ đối tác; (1) thông tin khách của bill thống nhất ⇒ nhập tay;
    /// (2) cùng một đối tác khác «Khách lẻ» ⇒ đối tác; (3) trống. Trả về: người mua hoặc null. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<EInvoiceBuyerDTO?> PrefillBuyerAsync(IReadOnlyList<EInvoiceBillFacts> bills, CancellationToken ct)
    {
        if (bills.Count == 0)
            return null;
        var partnerIds = bills.Select(x => x.PartnerId).Distinct().ToList();
        Partner? partner = null;
        if (partnerIds.Count == 1 && partnerIds[0] is { } pid)
        {
            partner = await _partners.GetByIdAsync(pid, cancellationToken: ct);
            if (partner is { IsDefault: true })
                partner = null;
        }
        if (partner is not null)
        {
            var groupIds = bills.Select(x => x.PartnerGroupId ?? 0).Distinct().ToList();
            var groups = await _partnerGroups.GetAllAsync(x => groupIds.Contains(x.Id), ct);
            if (groups.Count == groupIds.Count && groups.All(x => x.IsOta))
                return FromPartner(partner);
        }
        var infos = await _bills.PageInfosAsync(bills.Select(x => x.Key).ToList(), ct);
        if (infos.Count == bills.Count && infos.Values.All(x => !string.IsNullOrWhiteSpace(x.ReceiverName)))
        {
            var first = infos.Values.First();
            var sameName = infos.Values.All(x => string.Equals(x.ReceiverName!.Trim(), first.ReceiverName!.Trim(), StringComparison.OrdinalIgnoreCase));
            var sameTax = infos.Values.All(x => string.Equals(Clean(x.ReceiverTaxCode), Clean(first.ReceiverTaxCode), StringComparison.Ordinal));
            if (sameName && sameTax)
            {
                var fromBill = new EInvoiceBuyerDTO
                {
                    SourceType = EInvoiceBuyerSourceType.Manual, Name = first.ReceiverName!.Trim(), TaxCode = Clean(first.ReceiverTaxCode), Address = Clean(first.ReceiverAddress), Email = Clean(first.ReceiverEmail),
                };
                fromBill.Kind = fromBill.TaxCode is not null ? EInvoiceBuyerKind.Organization
                    : string.Equals(fromBill.Name, "Khách lẻ", StringComparison.OrdinalIgnoreCase) ? EInvoiceBuyerKind.Consumer : EInvoiceBuyerKind.Individual;
                if (fromBill.Kind == EInvoiceBuyerKind.Consumer)
                    EInvoiceBuyerRules.Normalize(fromBill);
                return fromBill;
            }
        }
        return partner is null ? null : FromPartner(partner);
    }

    /// <summary>Kiểm hình dạng lệnh lập / sửa nháp ĐỘC LẬP giao diện (gọi thẳng API — lessons #13): bill, người mua, loại hoá đơn, có mã, hình thức thanh toán, gộp dòng bắt buộc.</summary>
    private static APIResponse<EInvoiceWriteResultDTO>? ValidateDraftInput(List<EInvoiceBillInput>? bills, EInvoiceBuyerInput? buyer, EInvoiceType? invoiceType, bool? hasTaxAuthorityCode, EPaymentMethodType? paymentMethod, bool? linesMerged)
    {
        if (Keys(bills).Count == 0)
            return Reject(EInvoiceRules.CodeRequired, EInvoiceRules.MsgNoBill, "Bills");
        if (buyer?.SourceType is null)
            return Reject(EInvoiceRules.CodeRequired, EInvoiceRules.MsgBuyerNameRequired, "Buyer");
        if (invoiceType is null || !Enum.IsDefined(invoiceType.Value))
            return Reject(EInvoiceRules.CodeRequired, "Loại hoá đơn không được để trống", "InvoiceType");
        if (hasTaxAuthorityCode is null)
            return Reject(EInvoiceRules.CodeRequired, "Loại có mã / không mã không được để trống", "HasTaxAuthorityCode");
        if (paymentMethod is null || !Enum.IsDefined(paymentMethod.Value))
            return Reject(EInvoiceRules.CodeRequired, "Hình thức thanh toán không được để trống", "PaymentMethod");
        return linesMerged is null ? Reject(EInvoiceRules.CodeRequired, "Tuỳ chọn gộp dòng không được để trống", "LinesMerged") : null;
    }

    /// <summary>Thông tin bên mua lấy từ đối tác.</summary>
    private static EInvoiceBuyerDTO FromPartner(Partner partner) => new()
    {
        SourceType = EInvoiceBuyerSourceType.Partner, SourceId = partner.Id, Name = partner.Name.Trim(), TaxCode = Clean(partner.TaxCode), Address = Clean(partner.Address), Email = Clean(partner.Email),
        Kind = EInvoiceBuyerKind.Organization,
    };
}

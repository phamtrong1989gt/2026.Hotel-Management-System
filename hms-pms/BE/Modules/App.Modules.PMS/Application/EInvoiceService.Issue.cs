using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class EInvoiceService
{
    /// <inheritdoc />
    /// <remarks>[Rule] K40 + Thử lại — R-09-02-11…25, 30…34, 45 (lượt trước bị ngắt giữa chừng ⇒ chưa rõ kết quả), 46 (đã giữ chỗ thì không theo token huỷ của request). [Side-effect] Giao dịch giữ chỗ (IssueStartedAt / IssueRequestId) → gọi bộ chuyển đổi NGOÀI giao dịch (mỗi cuộc gọi một log) → TX-15 ghi kết quả.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> Issue(EInvoiceIssueCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => null, (requestId, timeout) => IssueFlowAsync(requestId, command.Id!.Value, command.ManualReconcileConfirmed == true, timeout, ct), ct, inTransaction: false);

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-02-20, 21: Tra cứu; Đã phát hành ⇒ Issued + EV-12; Chưa có ⇒ xoá cờ chưa rõ; Đang xử lý / lỗi ⇒ không đổi. Không tính vào giới hạn thử. [Side-effect] Log Query + có thể TX-15.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> Reconcile(EInvoiceReconcileCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => null, async (requestId, timeout) =>
        {
            var id = command.Id!.Value;
            var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct) ?? throw new EInvoiceAbortException(EInvoiceRules.CodeNotFound, EInvoiceRules.MsgNotFound);
            if (invoice.Status != EInvoiceStatus.Signed)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            var (config, adapter, problem) = await SnapshotAdapterAsync(invoice, ct);
            if (adapter is null)
                return Reject(problem!.Code, problem.Message);
            if (!adapter.Capabilities.SupportsQuery)
                return Reject(EInvoiceRules.CodeOperationNotSupported, EInvoiceRules.MsgNoQuery);
            var query = await QueryAsync(invoice, config!, adapter, ct);
            if (query.Outcome != EInvoiceAdapterOutcome.Success)
                return Reject(EInvoiceRules.CodeProviderProcessing, EInvoiceRules.Shorten(query.Message) is { Length: > 0 } m ? m : EInvoiceRules.MsgProviderProcessing);
            return query.QueryState switch
            {
                EInvoiceQueryState.Issued => await FinalizeIssuedAsync(requestId, id, query, countAttempt: false, timeout, ct),
                EInvoiceQueryState.NotFound => await _transaction.ExecuteInTransactionAsync(async () =>
                {
                    await BeginTx15Async([], [], [id], null, timeout, ct);
                    var tracked = await LoadTrackedAsync(id, ct);
                    if (tracked.Status != EInvoiceStatus.Signed)
                        throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
                    var wasUnknown = tracked.IssueUnknownResult;
                    tracked.IssueUnknownResult = false;
                    Touch(tracked);
                    await WriteLogAsync(id, $"ReconcileInvoice: đối soát hoá đơn {id} — nhà cung cấp chưa có hoá đơn", [$"Kết quả chưa rõ: {ChangeLogText.FlagText(wasUnknown, "Có", "Không")} → Không"]);
                    return await SaveOkAsync(requestId, [tracked], ct);
                }, IsolationLevel.ReadCommitted, ct),
                _ => Reject(EInvoiceRules.CodeProviderProcessing, EInvoiceRules.MsgProviderProcessing),
            };
        }, ct, inTransaction: false);

    /// <summary>
    /// Luồng K40 dùng chung cho Phát hành / Thử lại / pha hai của Ký và phát hành. <paramref name="requestId"/> null ⇒ không lưu CommandRequest (pha hai — RequestId đã lưu ở pha một).
    /// Trả về: OK hoặc từ chối (không lưu). Tác dụng phụ: giao dịch giữ chỗ, log mỗi cuộc gọi, TX-15 ghi kết quả.
    /// </summary>
    private async Task<APIResponse<EInvoiceWriteResultDTO>> IssueFlowAsync(string? requestId, int id, bool manualConfirmed, TimeSpan timeout, CancellationToken ct)
    {
        var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct) ?? throw new EInvoiceAbortException(EInvoiceRules.CodeNotFound, EInvoiceRules.MsgNotFound);
        if (invoice.Status != EInvoiceStatus.Signed)
            throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: requestId is not null);
        var (config, adapter, problem) = await SnapshotAdapterAsync(invoice, ct);
        if (adapter is null)
            return Reject(problem!.Code, problem.Message);
        var settings = await SettingsAsync(ct);
        var logged = await MaxLoggedAttemptAsync(invoice, ct);
        if (Math.Max(invoice.IssueAttemptCount, logged) >= settings.MaxIssueAttempts)
            return Reject(EInvoiceRules.CodeAttemptLimit, EInvoiceRules.MsgAttemptLimit);   // trần đếm cả lần gọi đã ghi log mà chưa ghi được kết quả (review vòng 2 mục 3)

        // (0) «Đã thử» xét theo IssueRequestId + log nhà cung cấp, KHÔNG chỉ IssueAttemptCount (review vòng 1 mục 4): lần gọi đã ghi log mà TX-15 ghi kết quả thất bại
        //     (ERR-BUSY, mất kết nối CSDL…) ⇒ số lần thử chưa tăng nhưng nhà cung cấp có thể đã nhận ⇒ coi như CHƯA RÕ kết quả: tra cứu trước hoặc đòi tick (R-09-02-19, 21, 22).
        var caps = adapter.Capabilities;
        var unrecorded = logged > invoice.IssueAttemptCount;
        // (0b) Lượt trước BỊ NGẮT GIỮA CHỪNG (R-09-02-45 — review độc lập 2026-12-25 mục G-2): còn IssueStartedAt đã quá thời gian giữ mà chưa ai xoá ⇒ lượt đó đã giữ chỗ nhưng không ghi được
        //      kết quả LẪN log (máy chủ dừng, mất kết nối CSDL ngay sau cuộc gọi…) ⇒ số lần thử = 0, log trống, nhưng nhà cung cấp có thể ĐÃ nhận ⇒ CHƯA RÕ kết quả: tra cứu trước hoặc đòi tick,
        //      KHÔNG gửi lại mù. Cờ IssueUnknownResult cũng tính là «đã thử»: bước giữ chỗ đặt cờ này để dấu «chưa rõ» còn lại sau khi mốc bị ghi đè / bị xoá bởi một lần tra cứu chưa có kết quả.
        var interrupted = EInvoiceRules.IssueInterrupted(invoice.IssueStartedAt, AppClock.Now);
        var tried = invoice.IssueAttemptCount > 0 || unrecorded || interrupted || invoice.IssueUnknownResult;
        var expired = tried && await DedupExpiredAsync(invoice, caps, ct);
        var queryFirst = tried && caps.SupportsQuery && !expired;
        var needsManual = tried && !queryFirst && (invoice.IssueUnknownResult || unrecorded || expired || interrupted);
        if (needsManual && !manualConfirmed)
            return Reject(EInvoiceRules.CodeReconcileRequired, EInvoiceRules.MsgReconcileRequired);   // trước khi giữ chỗ ⇒ không có gì phải nhả

        var reservedAt = default(DateTime);   // mốc CHÍNH lượt này ghi ở bước (1) — để bước (1c) chỉ nhả đúng mốc của mình
        // (1) Giữ chỗ ở giao dịch RIÊNG trước khi gọi (R-09-02-12, 13); tick xác nhận đối soát tay được DÙNG ⇒ một dòng nhật ký cùng giao dịch (R-09-02-21, 41).
        var reserved = await _transaction.ExecuteInTransactionAsync(async () =>
        {
            await _rowLock.LockInvoicesAsync([id], timeout, ct);
            var tracked = await LoadTrackedAsync(id, ct);
            if (tracked.Status != EInvoiceStatus.Signed)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: requestId is not null);
            var now = AppClock.Now;
            var stale = false;
            if (tracked.IssueStartedAt is { } started)
            {
                if (now - started < EInvoiceRules.IssueHold)
                    return false;   // lượt khác đang giữ chỗ
                // Mốc đã quá thời gian giữ mà chưa ai xoá = lượt trước bị ngắt giữa chừng (R-09-02-45). Lượt này phải ĐÃ tính tới nó ở bước (0b) (tra cứu trước / tick đối soát tay). Bản đọc TRƯỚC khoá
                // chưa thấy (mốc vừa quá hạn giữa hai lần đọc, hoặc một lượt khác vừa giữ chỗ rồi đứt) ⇒ từ chối như «đang phát hành»; lần bấm sau đi đúng nhánh — KHÔNG gửi mù (đọc lại DƯỚI khoá, lessons #26).
                if (!interrupted)
                    return false;
                stale = true;
            }
            var startLines = new List<string>();
            if (needsManual)
                startLines.Add(EInvoiceRules.ManualReconcileLog);
            if (stale)
            {
                // Giữ dấu «chưa rõ kết quả» qua lần ghi đè IssueStartedAt ngay dưới đây: chỉ được xoá khi có kết luận (Issued / từ chối rõ / đối soát «Chưa có»).
                startLines.Add(EInvoiceRules.InterruptedIssueLog);
                if (!tracked.IssueUnknownResult)
                    startLines.Add($"Kết quả chưa rõ: {ChangeLogText.FlagText(false, "Có", "Không")} → {ChangeLogText.FlagText(true, "Có", "Không")}");
                tracked.IssueUnknownResult = true;
            }
            tracked.IssueStartedAt = now;
            reservedAt = now;
            tracked.IssueRequestId ??= Guid.NewGuid().ToString("N").ToUpperInvariant();
            tracked.ProviderEnvironment ??= config!.EnvironmentLabel ?? EInvoiceEnvironment.Thu;
            Touch(tracked);
            await WriteLogAsync(id, $"IssueInvoiceStart: bắt đầu phát hành hoá đơn {id} (lần {tracked.IssueAttemptCount + 1})", startLines);
            await _invoices.SaveChangesAsync(ct);
            return true;
        }, IsolationLevel.ReadCommitted, ct);
        if (!reserved)
            return Reject(EInvoiceRules.CodeIssueInProgress, EInvoiceRules.MsgIssueInProgress);
        // (1b) ĐÃ giữ chỗ ⇒ từ đây KHÔNG theo token huỷ của request (R-09-02-46 — review độc lập 2026-12-25 mục G-2): đóng tab / F5 / cổng mạng cắt kết nối giữa lúc đang gọi nhà cung cấp
        //      không được làm mất dòng log và việc ghi kết quả (yêu cầu có thể đã tới nhà cung cấp). Mỗi cuộc gọi vẫn có trần 60 giây (CallAdapterAsync); máy chủ dừng hẳn giữa chừng
        //      ⇒ lần bấm sau thấy mốc cũ ở bước (0b). Cùng nguyên tắc với lô Buồng phòng / sự kiện sau Đóng ngày.
        var work = CancellationToken.None;
        // (1c) Mọi việc TRƯỚC lệnh gửi đầu tiên (đọc lại, tra cứu, dựng tài liệu) mà hỏng thì lượt NÀY chưa gửi gì tới nhà cung cấp ⇒ nhả mốc vừa giữ rồi mới ném tiếp. Để mốc ở lại thì sau 5 phút
        //      lần bấm kế bị coi là «lượt trước bị ngắt» và đòi đối soát / tick oan (R-09-02-45). Dấu «chưa rõ» của lượt TRƯỚC (nếu có) không mất: cờ IssueUnknownResult đã đặt ở bước (1), log lần gọi còn nguyên.
        int attemptNo;
        EInvoiceAdapterContext context;
        EInvoiceDocument document;
        try
        {
            invoice = (await _invoices.GetByIdAsync(id, cancellationToken: work))!;

            // (2) Thử lại có tra cứu: «Đã phát hành» ⇒ ghi Issued, không gửi lại; «Đang xử lý» / lỗi tra cứu ⇒ chặn (R-09-02-19).
            if (queryFirst)
            {
                var query = await QueryAsync(invoice, config!, adapter, work);
                if (query.Outcome == EInvoiceAdapterOutcome.Success && query.QueryState == EInvoiceQueryState.Issued)
                    return await FinalizeIssuedAsync(requestId, id, query, countAttempt: false, timeout, work);
                if (query.Outcome != EInvoiceAdapterOutcome.Success || query.QueryState == EInvoiceQueryState.Processing)
                    return await RecordFailureAsync(id, EInvoiceRules.CodeProviderProcessing, EInvoiceRules.MsgProviderProcessing, countAttempt: false, unknown: null, timeout, work);
            }

            // (3) Gọi bộ chuyển đổi NGOÀI giao dịch (R-09-02-13, 24, 25).
            attemptNo = Math.Max(invoice.IssueAttemptCount, await MaxLoggedAttemptAsync(invoice, work)) + 1;   // = max(log) + 1 — không trùng số lần với lần gọi đã ghi log (review vòng 2 mục 3)
            context = await AdapterContextAsync(config!, work);
            document = await DocumentAsync(invoice, work);
        }
        catch
        {
            await ReleaseIssueHoldAsync(id, reservedAt, timeout);
            throw;
        }

        EInvoiceAdapterResult result;
        if (invoice.RelationType == (byte)EInvoiceRelationType.Adjustment)
            result = await CallAndLogAsync(invoice, EInvoiceProviderLogAction.Adjust, attemptNo, () => adapter.AdjustAsync(context, document, work), work);
        else if (invoice.RelationType == (byte)EInvoiceRelationType.Replacement)
            result = await CallAndLogAsync(invoice, EInvoiceProviderLogAction.Replace, attemptNo, () => adapter.ReplaceAsync(context, document, work), work);
        else
        {
            if (caps.IssueMode == EInvoiceIssueMode.TwoStep && document.ProviderRefs.Count == 0)
            {
                var created = await CallAndLogAsync(invoice, EInvoiceProviderLogAction.Create, attemptNo, () => adapter.CreateDraftAsync(context, document, work), work);
                if (created.Outcome != EInvoiceAdapterOutcome.Success)
                    return await FailureFromAsync(id, created, timeout, work);
                await WriteProviderRefsAsync(id, created.NewRefs, work);
                document = await DocumentAsync(invoice, work);
            }
            result = await CallAndLogAsync(invoice, EInvoiceProviderLogAction.Sign, attemptNo, () => adapter.SignAsync(context, document, work), work);
        }
        await WriteProviderRefsAsync(id, result.NewRefs, work);
        if (result.Outcome != EInvoiceAdapterOutcome.Success)
            return await FailureFromAsync(id, result, timeout, work);
        return await FinalizeIssuedAsync(requestId, id, result, countAttempt: true, timeout, work);
    }

    /// <summary>
    /// Nhả mốc <c>IssueStartedAt</c> mà CHÍNH lượt này vừa giữ khi nó hỏng TRƯỚC lệnh gửi đầu tiên (R-09-02-45): lượt này chưa gửi gì tới nhà cung cấp nên không được để mốc ở lại.
    /// Chỉ xoá khi hoá đơn còn Đã ký và mốc còn ĐÚNG là mốc của lượt này (đọc lại dưới khoá, bỏ thay đổi dở trong bộ nhớ của bước vừa hỏng); KHÔNG đụng cờ chưa rõ kết quả và số lần thử.
    /// Không theo token của request (đã giữ chỗ — R-09-02-46). Lỗi của chính việc nhả bị nuốt và ghi cảnh báo: mốc ở lại ⇒ lần bấm kế đi nhánh đối soát — vẫn an toàn.
    /// Tác dụng phụ: một giao dịch ghi + nhật ký.
    /// </summary>
    private async Task ReleaseIssueHoldAsync(int id, DateTime reservedAt, TimeSpan timeout)
    {
        var none = CancellationToken.None;
        try
        {
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await BeginTx15Async([], [], [id], null, timeout, none);
                var tracked = await LoadTrackedAsync(id, none);
                await _invoices.ReloadEntityAsync(tracked, none);   // bước vừa hỏng có thể đã sửa dở bản đang theo dõi — chỉ quyết định trên dữ liệu ĐÃ lưu
                if (tracked.Status != EInvoiceStatus.Signed || tracked.IssueStartedAt != reservedAt)
                    return;
                tracked.IssueStartedAt = null;
                Touch(tracked);
                await WriteLogAsync(id, $"IssueInvoiceAborted: lượt phát hành hoá đơn {id} dừng trước khi gửi nhà cung cấp", []);
                await _invoices.SaveChangesAsync(none);
            }, IsolationLevel.ReadCommitted, none);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Hoá đơn: không nhả được mốc bắt đầu phát hành của hoá đơn {InvoiceId} — lần bấm sau sẽ phải đối soát", id);
        }
    }

    /// <summary>
    /// Ghi kết quả phát hành THÀNH CÔNG trong TX-15 (R-09-02-15, 16, 25; R-09-03-12): kiểm điều kiện thành công (số hoá đơn đủ, mã CQT khi khai có trả), số trùng ⇒ INVOICE_NUMBER_DUPLICATE;
    /// Issued + gốc Adjusted / Replaced (+ mở khoá bill gốc không còn trong thay thế) + EV-12 (điểm móc) + nhật ký IssueInvoice.
    /// </summary>
    private async Task<APIResponse<EInvoiceWriteResultDTO>> FinalizeIssuedAsync(string? requestId, int id, EInvoiceAdapterResult result, bool countAttempt, TimeSpan timeout, CancellationToken ct)
    {
        var peek = (await _invoices.GetByIdAsync(id, cancellationToken: ct))!;
        var number = (result.InvoiceNumber ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(peek.SeriesSymbol) && number.StartsWith(peek.SeriesSymbol, StringComparison.Ordinal))
            number = number[peek.SeriesSymbol.Length..];
        if (number.Length == 0 || number.Length > 20 || !number.Any(char.IsDigit))
            return await RecordFailureAsync(id, EInvoiceRules.CodeProviderUnknown, EInvoiceRules.MsgProviderUnknown, countAttempt, unknown: true, timeout, ct);   // R-09-02-30: thiếu điều kiện thành công ⇒ chưa rõ
        var (_, adapter, _) = await SnapshotAdapterAsync(peek, ct);
        if (peek.HasTaxAuthorityCode && adapter is { Capabilities.ReturnsTaxAuthorityCode: true } && string.IsNullOrWhiteSpace(result.TaxAuthorityCode))
            return await RecordFailureAsync(id, EInvoiceRules.CodeTaxAuthorityMissing, EInvoiceRules.MsgTaxAuthorityMissing, countAttempt, unknown: false, timeout, ct);
        if (await _invoices.AnyAsync(x => x.Id != id && x.TemplateNo == peek.TemplateNo && x.SeriesSymbol == peek.SeriesSymbol && x.InvoiceNumber == number, ct))
            return await RecordFailureAsync(id, EInvoiceRules.CodeInvoiceNumberDuplicate, EInvoiceRules.MsgInvoiceNumberDuplicate, countAttempt, unknown: false, timeout, ct);

        return await _transaction.ExecuteInTransactionAsync(async () =>
        {
            var reservationIds = (await _invoiceBills.GetAllAsync(x => x.EInvoiceId == id, ct)).Select(x => x.ReservationId).ToList();
            var lockIds = new List<int> { id };
            if (peek.RelatedInvoiceId is { } relatedId)
                lockIds.Add(relatedId);
            await BeginTx15Async(reservationIds, [], lockIds, null, timeout, ct);
            var invoice = await LoadTrackedAsync(id, ct);
            if (invoice.Status != EInvoiceStatus.Signed)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: requestId is not null);
            var logLines = new List<string> { $"Trạng thái: {EInvoiceStatus.Signed.ToDisplayName()} → {EInvoiceStatus.Issued.ToDisplayName()}", $"Số hoá đơn: {ChangeLogText.Empty} → {number}" };
            if (invoice.RelatedInvoiceId is { } originalId)
                logLines.AddRange(await ApplyOriginalOnIssueAsync(invoice, originalId, ct));
            invoice.Status = EInvoiceStatus.Issued;
            invoice.InvoiceNumber = number;
            invoice.LookupCode = result.LookupCode;
            invoice.ProviderInvoiceId = result.ProviderInvoiceId ?? invoice.ProviderInvoiceId;
            invoice.TaxAuthorityCode = string.IsNullOrWhiteSpace(result.TaxAuthorityCode) ? null : result.TaxAuthorityCode;
            invoice.IssuedAt = result.IssuedAt ?? AppClock.Now;
            invoice.IssuedBy = _currentUser.UserId;
            invoice.IssueStartedAt = null;
            invoice.IssueUnknownResult = false;
            invoice.IssueAttemptCount = await SyncedAttemptCountAsync(invoice, countAttempt, ct);
            Touch(invoice);
            await _issuedPublisher.PublishAsync(new EInvoiceIssuedEvent(invoice.Id, invoice.HotelId, invoice.InvoiceNumber, invoice.BuyerName, invoice.BuyerEmail, invoice.LookupCode,
                invoice.BuyerSourceType == (byte)EInvoiceBuyerSourceType.Customer ? invoice.BuyerSourceId : null), ct);
            await WriteLogAsync(id, $"{EInvoiceRules.ActionIssue}: phát hành hoá đơn {id}", logLines);
            if (requestId is not null)
                return await SaveOkAsync(requestId, [invoice], ct);
            await _invoices.SaveChangesAsync(ct);
            return APIResponseWith<EInvoiceWriteResultDTO>.StatusOk(new EInvoiceWriteResultDTO { ResultCode = CommandRequestGuard.CodeOk, InvoiceIds = [id], Status = invoice.Status, Stamp = Stamp(invoice) });
        }, IsolationLevel.ReadCommitted, ct);
    }

    /// <summary>Gốc của hoá đơn quan hệ khi phát hành (R-09-02-25, R-09-03-10, 12): điều chỉnh ⇒ Issued / Adjusted → Adjusted (giữ khoá); thay thế ⇒ Issued → Replaced + mở khoá bill gốc còn khoá. Sai trạng thái ⇒ ERR-STATE.</summary>
    private async Task<List<string>> ApplyOriginalOnIssueAsync(EInvoice invoice, int originalId, CancellationToken ct)
    {
        var original = await LoadTrackedAsync(originalId, ct);
        var before = original.Status;
        if (invoice.RelationType == (byte)EInvoiceRelationType.Adjustment)
        {
            if (original.Status is not (EInvoiceStatus.Issued or EInvoiceStatus.Adjusted))
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            original.Status = EInvoiceStatus.Adjusted;
        }
        else
        {
            if (original.Status != EInvoiceStatus.Issued)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            original.Status = EInvoiceStatus.Replaced;
            foreach (var row in await _invoiceBills.SearchAsync(false, x => x.EInvoiceId == originalId && x.IsLocked, cancellationToken: ct))
                row.IsLocked = false;
        }
        Touch(original);
        await WriteLogAsync(originalId, $"{EInvoiceRules.ActionIssue}: hoá đơn gốc {originalId} do phát hành hoá đơn {invoice.Id}", [$"Trạng thái: {before.ToDisplayName()} → {original.Status.ToDisplayName()}"]);
        return [$"Hoá đơn gốc {originalId}: {before.ToDisplayName()} → {original.Status.ToDisplayName()}"];
    }

    /// <summary>
    /// Ghi kết quả KHÔNG thành công trong TX-15 (R-09-02-17, 18, 23): xoá <c>IssueStartedAt</c>; <paramref name="countAttempt"/> ⇒ tăng số lần thử; <paramref name="unknown"/> có giá trị ⇒ đặt cờ chưa rõ.
    /// Trả về: từ chối (KHÔNG lưu theo RequestId). Tác dụng phụ: một giao dịch ghi + nhật ký.
    /// </summary>
    private async Task<APIResponse<EInvoiceWriteResultDTO>> RecordFailureAsync(int id, string code, string message, bool countAttempt, bool? unknown, TimeSpan timeout, CancellationToken ct)
    {
        await _transaction.ExecuteInTransactionAsync(async () =>
        {
            await BeginTx15Async([], [], [id], null, timeout, ct);
            var tracked = await LoadTrackedAsync(id, ct);
            if (tracked.Status != EInvoiceStatus.Signed)
                return;
            tracked.IssueStartedAt = null;
            var before = tracked.IssueAttemptCount;
            tracked.IssueAttemptCount = await SyncedAttemptCountAsync(tracked, countAttempt, ct);
            if (unknown is { } flag)
                tracked.IssueUnknownResult = flag;
            Touch(tracked);
            await WriteLogAsync(id, $"IssueInvoiceFailed: phát hành hoá đơn {id} chưa thành công — {code}", tracked.IssueAttemptCount != before ? [$"Số lần thử: {before} → {tracked.IssueAttemptCount}"] : []);
            await _invoices.SaveChangesAsync(ct);
        }, IsolationLevel.ReadCommitted, ct);
        return Reject(code, message);
    }

    /// <summary>Chuyển kết quả lỗi của bộ chuyển đổi sang ghi kết quả (từ chối vì ngày KHÔNG tăng số lần thử — R-09-02-23).</summary>
    private Task<APIResponse<EInvoiceWriteResultDTO>> FailureFromAsync(int id, EInvoiceAdapterResult result, TimeSpan timeout, CancellationToken ct)
    {
        if (result.Outcome == EInvoiceAdapterOutcome.Unknown)
            return RecordFailureAsync(id, EInvoiceRules.CodeProviderUnknown, EInvoiceRules.MsgProviderUnknown, countAttempt: result.Called, unknown: true, timeout, ct);
        if (result.Code == EInvoiceRules.CodeIssueDateRejected)
            return RecordFailureAsync(id, EInvoiceRules.CodeIssueDateRejected, EInvoiceRules.MsgIssueDateRejected(null), countAttempt: false, unknown: false, timeout, ct);
        var message = EInvoiceRules.Shorten(result.Message);
        return RecordFailureAsync(id, EInvoiceRules.CodeProviderRejected, message.Length > 0 ? message : "Nhà cung cấp từ chối phát hành", countAttempt: result.Called, unknown: false, timeout, ct);
    }

    /// <summary>Gọi một lệnh bộ chuyển đổi rồi ghi MỘT dòng log (khi thật sự gọi — R-09-02-31, 33). Số lần thử của log đặt SAU khi biết kết quả: từ chối vì ngày ⇒ AttemptNo = null (R-09-02-23 — không tính lần thử, không bị coi là «đã gọi chưa ghi kết quả»).</summary>
    private async Task<EInvoiceAdapterResult> CallAndLogAsync(EInvoice invoice, EInvoiceProviderLogAction action, int? attemptNo, Func<Task<EInvoiceAdapterResult>> call, CancellationToken ct)
    {
        var result = await CallAdapterAsync(call, ct);
        var loggedAttempt = result.Code == EInvoiceRules.CodeIssueDateRejected ? null : attemptNo;
        if (result.Called)
            await WriteProviderLogAsync(invoice.Id, action, invoice.IssueRequestId, loggedAttempt, result.RequestPayload, result.ResponsePayload ?? result.Message, result.Outcome == EInvoiceAdapterOutcome.Success, ct);
        return result;
    }

    /// <summary>Tra cứu theo <c>IssueRequestId</c> / <c>ProviderInvoiceId</c> (log Query, không tính vào giới hạn thử — R-09-02-20).</summary>
    private async Task<EInvoiceAdapterResult> QueryAsync(EInvoice invoice, EInvoiceProviderConfig config, IEInvoiceAdapter adapter, CancellationToken ct)
    {
        var context = await AdapterContextAsync(config, ct);
        var document = await DocumentAsync(invoice, ct);
        return await CallAndLogAsync(invoice, EInvoiceProviderLogAction.Query, null, () => adapter.QueryAsync(context, document, ct), ct);
    }

    /// <summary>Cấu hình hoá đơn ĐÃ CHỤP lúc ký + bộ chuyển đổi của nó (R-09-02-11: dùng đúng cấu hình đó kể cả khi cấu hình hiện hành đã đổi).</summary>
    private async Task<(EInvoiceProviderConfig? Config, IEInvoiceAdapter? Adapter, EInvoiceIssueDTO? Problem)> SnapshotAdapterAsync(EInvoice invoice, CancellationToken ct)
    {
        var config = invoice.ProviderConfigId is { } cid ? await _configs.GetByIdAsync(cid, cancellationToken: ct) : null;
        var (adapter, problem) = ResolveAdapter(config);
        return (config, adapter, problem);
    }

    /// <summary>Số lần thử ghi vào hoá đơn khi ghi kết quả: cộng một khi <paramref name="countAttempt"/>, rồi kéo lên bằng số lần gọi lớn nhất đã ghi log (lần gọi trước ghi kết quả thất bại) để trần MaxIssueAttempts đếm đúng.</summary>
    private async Task<int> SyncedAttemptCountAsync(EInvoice invoice, bool countAttempt, CancellationToken ct)
        => Math.Max(invoice.IssueAttemptCount + (countAttempt ? 1 : 0), await MaxLoggedAttemptAsync(invoice, ct));

    /// <summary>Số thứ tự lần gọi lớn nhất đã ghi log cho <c>IssueRequestId</c> của hoá đơn (0 khi chưa gọi) — so với <c>IssueAttemptCount</c> để biết lần trước có ghi được kết quả không.</summary>
    private async Task<int> MaxLoggedAttemptAsync(EInvoice invoice, CancellationToken ct)
    {
        if (invoice.IssueRequestId is not { } requestId)
            return 0;
        // Chỉ lệnh CÓ THỂ phát hành (Ký / một bước, Điều chỉnh, Thay thế): «Tạo nháp» hai bước không phát hành ⇒ không đếm — lần Tạo nháp thành công rồi Ký bị từ chối vì ngày không bị tính (R-09-02-23; review vòng 3).
        var attempts = await _providerLogs.SearchAsync(x => x.EInvoiceId == invoice.Id && x.RequestId == requestId && x.AttemptNo != null
                && (x.Action == EInvoiceProviderLogAction.Sign || x.Action == EInvoiceProviderLogAction.Adjust || x.Action == EInvoiceProviderLogAction.Replace), select: x => x.AttemptNo!.Value, cancellationToken: ct);
        return attempts.Count == 0 ? 0 : attempts.Max();
    }

    /// <summary>Khoá chống trùng đã hết hạn (R-09-02-22): giờ hiện tại &gt; CreatedDate của log đầu tiên mang IssueRequestId + thời hạn khai của bộ chuyển đổi.</summary>
    private async Task<bool> DedupExpiredAsync(EInvoice invoice, EInvoiceAdapterCapabilities caps, CancellationToken ct)
    {
        if (caps.DedupWindow is not { } window || invoice.IssueRequestId is null)
            return false;
        var requestId = invoice.IssueRequestId;
        var first = (await _providerLogs.SearchTopAsync(1, x => x.EInvoiceId == invoice.Id && x.RequestId == requestId, q => q.OrderBy(x => x.CreatedDate), cancellationToken: ct)).FirstOrDefault();
        // Lượt bị ngắt giữa chừng chưa kịp ghi dòng log nào (R-09-02-45) ⇒ mốc sớm nhất còn lại là IssueStartedAt của chính lượt đó.
        var since = first?.CreatedDate ?? invoice.IssueStartedAt;
        return since is { } at && AppClock.Now > at + window;
    }
}

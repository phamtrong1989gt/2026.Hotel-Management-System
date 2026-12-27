using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

public partial class EInvoiceService
{
    /// <summary>
    /// Bộ kiểm của bước Ký — dùng cho Kiểm tra (R-09-01-40), Xem trước (R-09-01-47) và Ký (R-09-02-3, 4, 27…29, 35): người mua (che / không còn / đối tác thiếu MST, địa chỉ), dòng + tổng, ánh xạ thuế hiện hành,
    /// GATE-10 từng bill (kiểm sẵn + DC-16), INV-23 (tập giao dịch + số tiền không đổi), lập chậm, rồi kiểm theo bảng khả năng / cấu hình / người bán.
    /// <paramref name="strictProvider"/> false (Kiểm tra) ⇒ thiếu cấu hình / bộ chuyển đổi chỉ cảnh báo và bỏ qua kiểm theo khả năng. Trả về: vướng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<List<EInvoiceIssueDTO>> SignIssuesAsync(EInvoice invoice, bool strictProvider, CancellationToken ct)
    {
        var issues = new List<EInvoiceIssueDTO>();
        var isAdjustment = invoice.RelationType == (byte)EInvoiceRelationType.Adjustment;
        if (invoice.BuyerPersonalDataCleared)
            issues.Add(Issue(EInvoiceRules.CodeBuyerAnonymized, EInvoiceRules.MsgBuyerCleared, EInvoiceIssueLevel.Block));
        if (string.IsNullOrWhiteSpace(invoice.BuyerName))
            issues.Add(Issue(EInvoiceRules.CodeRequired, EInvoiceRules.MsgBuyerNameRequired, EInvoiceIssueLevel.Block));
        if (invoice.BuyerSourceType == (byte)EInvoiceBuyerSourceType.Customer && invoice.BuyerSourceId is { } customerId)
            issues.AddRange((await CustomerIssuesAsync(customerId, lockCustomer: false, TimeSpan.Zero, ct)).Select(x => x.Code == EInvoiceRules.CodeBuyerAnonymized ? Issue(x.Code, EInvoiceRules.MsgBuyerCleared, x.Level) : x));
        if (!isAdjustment && invoice.BuyerSourceType == (byte)EInvoiceBuyerSourceType.Partner && (string.IsNullOrWhiteSpace(invoice.BuyerTaxCode) || string.IsNullOrWhiteSpace(invoice.BuyerAddress)))
            issues.Add(Issue(EInvoiceRules.CodePartnerIncomplete, EInvoiceRules.MsgPartnerIncomplete, EInvoiceIssueLevel.Block));
        else if (!string.IsNullOrWhiteSpace(invoice.BuyerTaxCode) && string.IsNullOrWhiteSpace(invoice.BuyerAddress))
            issues.Add(Issue(EInvoiceRules.CodeTaxCodeNoAddress, EInvoiceRules.MsgTaxCodeNoAddress, EInvoiceIssueLevel.Block));
        if (!EInvoiceLineBuilder.IsTaxCodeFormatOk(invoice.BuyerTaxCode))
            issues.Add(Issue(EInvoiceRules.CodeTaxCodeFormat, "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra", EInvoiceIssueLevel.Warn));

        // Người mua theo kiểu (quyết định #38): kiểm lại khi ký; nháp điều chỉnh không có khối người mua nên bỏ qua.
        if (!isAdjustment && !invoice.BuyerPersonalDataCleared)
        {
            var kind = invoice.BuyerKind is { } k ? (EInvoiceBuyerKind)k : (EInvoiceBuyerKind?)null;
            var foreigner = kind == EInvoiceBuyerKind.Individual && invoice.BuyerIdType == (byte)EInvoiceBuyerIdType.Passport;
            issues.AddRange(kind is null
                ? [Issue(EInvoiceRules.CodeBuyerKindMissing, EInvoiceRules.MsgBuyerKindMissingOnDraft, EInvoiceIssueLevel.Block)]
                : EInvoiceBuyerRules.Check(kind, (EInvoiceBuyerSourceType)invoice.BuyerSourceType, invoice.BuyerTaxCode, invoice.BuyerAddress, invoice.BuyerIdCard, foreigner, invoice.BuyerBudgetUnitCode, invoice.BuyerNationalityId));
        }

        var items = await _items.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct);
        var sources = await _itemSources.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct);
        var billRows = await _invoiceBills.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct);
        if (items.Count == 0)
            issues.Add(isAdjustment ? Issue(EInvoiceRules.CodeNoAdjustmentBill, EInvoiceRules.MsgNoAdjustmentBill, EInvoiceIssueLevel.Block) : Issue(EInvoiceRules.CodeRequired, EInvoiceRules.MsgNoBill, EInvoiceIssueLevel.Block));
        if (TotalIssue(invoice.TotalAmount, allowNonPositive: isAdjustment) is { } totalIssue)
            issues.Add(totalIssue);

        // Ánh xạ thuế hiện hành + INV-23 (R-09-02-4): đọc lại giao dịch nguồn.
        var map = await _bills.TaxMapAsync(ct);
        var txIds = items.Where(x => x.TransactionId is not null).Select(x => x.TransactionId!.Value).Concat(sources.Select(x => x.TransactionId)).Distinct().ToList();
        var txs = txIds.Count == 0 ? [] : await _transactions.GetAllAsync(x => txIds.Contains(x.Id), ct);
        var unmapped = txs.Where(x => EInvoiceBillReader.MapRate(map, x.TaxRate) is null).ToList();
        if (unmapped.Count > 0)
            issues.Add(Issue(EInvoiceRules.CodeTaxUnmapped, EInvoiceRules.MsgTaxUnmapped(unmapped.Select(x => Math.Round(x.TaxRate, 3)).Distinct().Order(), unmapped.Count), EInvoiceIssueLevel.Block));

        var ignore = new List<int> { invoice.Id };
        if (invoice.RelationType == (byte)EInvoiceRelationType.Replacement && invoice.RelatedInvoiceId is { } originalId)
            ignore.Add(originalId);
        var facts = await _bills.LoadAsync(Keys(billRows), ignore, ct);
        issues.AddRange(facts.SelectMany(x => x.Issues));
        var stored = items.Where(x => x.TransactionId is not null).Select(x => (Id: x.TransactionId!.Value, x.AmountBeforeTax, x.TaxAmount))
            .Concat(sources.Select(x => (Id: x.TransactionId, x.AmountBeforeTax, x.TaxAmount))).GroupBy(x => x.Id).ToDictionary(x => x.Key, x => x.First());
        foreach (var bill in facts.Where(x => x.Revenue.Count > 0))
        {
            var current = bill.Revenue.ToDictionary(x => x.Id);
            var invoiced = txs.Where(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page) == bill.Key).Select(x => x.Id).ToHashSet();
            var sameSet = invoiced.SetEquals(current.Keys);
            var sameAmounts = sameSet && current.Values.All(t => stored.TryGetValue(t.Id, out var s) && s.AmountBeforeTax + s.TaxAmount == t.Total);
            if (!sameAmounts)
                issues.Add(new EInvoiceIssueDTO
                {
                    Code = EInvoiceRules.CodeBillChanged, Message = EInvoiceRules.MsgBillChanged(bill.Name), Level = EInvoiceIssueLevel.Block,
                    ReservationId = bill.Key.ReservationId, FolioReservationRoomId = bill.Key.FolioReservationRoomId, Page = bill.Key.Page,
                });
        }

        // Quyết định #39: dòng điều chỉnh tay — tổng dòng phải bằng tổng giao dịch nguồn hiện hành (chặn khi ký).
        if (invoice.LinesAdjusted && !isAdjustment)
        {
            var lineTotal = items.Sum(x => x.AmountBeforeTax + x.TaxAmount);
            var sourceTotal = txs.Sum(x => x.Total);
            if (lineTotal != sourceTotal)
                issues.Add(Issue(EInvoiceRules.CodeTotalMismatch, EInvoiceRules.MsgTotalMismatch(lineTotal, sourceTotal), EInvoiceIssueLevel.Block));
        }

        // Lập chậm (CF-23 — R-09-02-35): cảnh báo, không chặn.
        var settings = await SettingsAsync(ct);
        var day = await _timeSystem.GetAsync(ct);
        var completed = facts.Where(x => x.CompletedDate is not null).Select(x => x.CompletedDate!.Value).DefaultIfEmpty().Max();
        if (settings.LateInvoiceWarnDays is { } lateDays && day is not null && completed != default)
        {
            var late = DateOnly.FromDateTime(day.Date).DayNumber - completed.DayNumber;
            if (late > lateDays)
                issues.Add(Issue(EInvoiceRules.CodeLateInvoice, EInvoiceRules.MsgLate(late, completed), EInvoiceIssueLevel.Warn));
        }

        // Kiểm theo bảng khả năng / cấu hình / người bán (R-09-02-14, 27…29).
        var config = await ActiveConfigAsync(ct);
        var (adapter, problem) = ResolveAdapter(config);
        if (adapter is null)
        {
            issues.Add(strictProvider ? problem! : Issue(problem!.Code, problem.Message, EInvoiceIssueLevel.Warn));
            return issues;
        }
        if (config!.EnvironmentLabel != EInvoiceEnvironment.That)
            issues.Add(Issue(EInvoiceRules.CodeSimulatorOnRealEnvironment, "Cấu hình nhà cung cấp đang ở chế độ Thử: hoá đơn phát hành lúc này đi vào môi trường thử của nhà cung cấp, không phải hoá đơn thật", EInvoiceIssueLevel.Warn));
        issues.AddRange(await ProviderIssuesAsync(invoice, items, txs, map, config, adapter, ct));
        return issues;
    }

    /// <summary>Chín kiểm theo bảng khả năng (R-09-02-27, 28) + ba kiểm cấu hình / người bán (R-09-02-29). Trả về: vướng. Tác dụng phụ: chỉ đọc.</summary>
    private async Task<List<EInvoiceIssueDTO>> ProviderIssuesAsync(EInvoice invoice, List<EInvoiceItem> items, List<Transaction> txs, Dictionary<decimal, ETaxRateType> map, EInvoiceProviderConfig config, IEInvoiceAdapter adapter, CancellationToken ct)
    {
        var caps = adapter.Capabilities;
        var issues = new List<EInvoiceIssueDTO>();
        var code = config.ProviderCode;
        var rates = items.Select(x => x.TaxRateType).Distinct().ToList();
        if (caps.MaxTaxRatesPerInvoice is { } maxRates && rates.Count > maxRates)
            issues.Add(Issue(EInvoiceRules.CodeTooManyTaxRates, $"Hoá đơn có {rates.Count} mức thuế mà nhà cung cấp {code} chỉ nhận {maxRates} mức mỗi hoá đơn; hãy tách các bill thành hoá đơn nháp riêng theo thuế suất; bill có nhiều mức thuế không lập được bằng nhà cung cấp này", EInvoiceIssueLevel.Block));
        if (caps.RequiresItemCode)
            issues.AddRange(items.Where(x => string.IsNullOrWhiteSpace(x.ItemCode)).Select(x => Issue(EInvoiceRules.CodeMissingItemCode, $"Nhà cung cấp {code} cần mã hàng: {EInvoiceRules.MsgMissingItemCode(x.LineNo)}", EInvoiceIssueLevel.Block)));
        if (caps.MaxLines is { } maxLines && items.Count > maxLines)
            issues.Add(Issue(EInvoiceRules.CodeProviderLineLimit, $"Hoá đơn có {items.Count} dòng, vượt {maxLines} dòng của nhà cung cấp {code}; hãy bỏ bớt bill hoặc bật Gộp dòng ở nháp", EInvoiceIssueLevel.Block));
        if (!caps.SupportsDiscountLine && items.Any(x => x.IsDiscountLine || x.AmountBeforeTax < 0))
            issues.Add(Issue(EInvoiceRules.CodeNoDiscountSupport, $"Nhà cung cấp {code} không hỗ trợ dòng chiết khấu / dòng âm", EInvoiceIssueLevel.Block));
        var rateById = txs.ToDictionary(x => x.Id, x => EInvoiceBillReader.MapRate(map, x.TaxRate));
        var currentTypes = items.Select(x => !invoice.LinesAdjusted && x.TransactionId is { } t && rateById.TryGetValue(t, out var r) && r is not null ? r.Value : x.TaxRateType).Distinct();
        foreach (var type in currentTypes.Where(x => !caps.TaxRateTypes.Contains(x)))
            issues.Add(Issue(EInvoiceRules.CodeTaxTypeUnsupported, $"Nhà cung cấp {code} không nhận loại thuế suất «{type.ToDisplayName()}»; hãy đổi nhà cung cấp hoặc xử lý ngoài phần mềm", EInvoiceIssueLevel.Block));
        if (invoice.RelatedInvoiceId is { } originalId)
        {
            var isAdjust = invoice.RelationType == (byte)EInvoiceRelationType.Adjustment;
            if (isAdjust ? !caps.SupportsAdjust : !caps.SupportsReplace)
                issues.Add(Issue(EInvoiceRules.CodeOperationUnsupportedAtSign, $"Nhà cung cấp {code} không có thao tác {(isAdjust ? "Điều chỉnh" : "Thay thế")}; hãy xoá nháp rồi xử lý trên cổng nhà cung cấp", EInvoiceIssueLevel.Block));
            var original = await _invoices.GetByIdAsync(originalId, cancellationToken: ct);
            if (original is not null && !string.Equals(original.ProviderCode, code, StringComparison.Ordinal))
                issues.Add(Issue(EInvoiceRules.CodeProviderDiffersFromOriginal, "Điều chỉnh hoặc thay thế chỉ làm qua nhà cung cấp của hoá đơn gốc", EInvoiceIssueLevel.Block));
        }

        var values = await _configValues.GetAllAsync(x => x.ProviderConfigId == config.Id, ct);
        var present = values.Where(x => !string.IsNullOrWhiteSpace(x.Value)).Select(x => x.KeyName).ToHashSet(StringComparer.Ordinal);
        var missing = new List<string>();
        if (caps.RequiresUsername && string.IsNullOrWhiteSpace(config.ApiUsername))
            missing.Add("ApiUsername");
        if (caps.RequiresSecret && string.IsNullOrWhiteSpace(config.ApiSecret))
            missing.Add("ApiSecret");
        missing.AddRange(caps.RequiredKeys.Where(x => !present.Contains(x)));
        issues.AddRange(missing.Select(k => Issue(EInvoiceRules.CodeMissingConfigKey, $"Cấu hình nhà cung cấp {code} thiếu khoá {k}, hãy bổ sung ở Cấu hình nhà cung cấp", EInvoiceIssueLevel.Block)));
        var letter = config.SeriesSymbol.FirstOrDefault(char.IsLetter);
        if (letter is 'C' or 'c' && !invoice.HasTaxAuthorityCode || letter is 'K' or 'k' && invoice.HasTaxAuthorityCode)
            issues.Add(Issue(EInvoiceRules.CodeSeriesMismatch, $"Ký hiệu {config.SeriesSymbol} không khớp loại có mã / không mã của hoá đơn", EInvoiceIssueLevel.Block));
        else if (letter is not ('C' or 'c' or 'K' or 'k'))
            issues.Add(Issue(EInvoiceRules.CodeSeriesMismatch, $"Ký hiệu {config.SeriesSymbol} không có chữ C hoặc K, hãy kiểm tra", EInvoiceIssueLevel.Warn));
        if (caps.SellerByAccount)
        {
            var hotel = await CurrentHotelAsync(ct);
            var account = values.FirstOrDefault(x => x.KeyName == EInvoiceProviderAdapters.AccountTaxCodeKey)?.Value;
            if (!string.Equals(Normalize(account), Normalize(hotel?.TaxCode), StringComparison.OrdinalIgnoreCase))
                issues.Add(Issue(EInvoiceRules.CodeSellerMismatch, $"Mã số thuế của tài khoản nhà cung cấp {code} khác mã số thuế của khách sạn",
                    config.EnvironmentLabel == EInvoiceEnvironment.That ? EInvoiceIssueLevel.Block : EInvoiceIssueLevel.Warn));
        }
        return issues;

        static string Normalize(string? value) => new((value ?? string.Empty).Where(c => c != ' ' && c != '-').ToArray());
    }

    /// <summary>Khách sạn đang làm việc (người bán — VW-07).</summary>
    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>Ảnh chụp hoá đơn cho bộ chuyển đổi (R-09-02-30) — chỉ bảng EInvoice*.</summary>
    private async Task<EInvoiceDocument> DocumentAsync(EInvoice invoice, CancellationToken ct)
    {
        var items = (await _items.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct)).OrderBy(x => x.LineNo).ToList();
        var summaries = await _taxSummaries.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct);
        var refs = (await _providerRefs.GetAllAsync(x => x.EInvoiceId == invoice.Id, ct)).ToDictionary(x => x.RefKey, x => x.RefValue);
        var original = invoice.RelatedInvoiceId is { } originalId ? await _invoices.GetByIdAsync(originalId, cancellationToken: ct) : null;
        var settings = await SettingsAsync(ct);
        return new EInvoiceDocument(invoice, items, summaries, original, refs, settings.SendBuyerIdToProvider);
    }

    /// <summary>
    /// Gọi bộ chuyển đổi với thời hạn 60 giây (R-09-02-13); ngoại lệ / quá hạn ⇒ Chưa rõ kết quả (R-09-02-30 — không lên giao diện dưới dạng ngoại lệ). Tác dụng phụ: theo bộ chuyển đổi.
    /// </summary>
    private async Task<EInvoiceAdapterResult> CallAdapterAsync(Func<Task<EInvoiceAdapterResult>> call, CancellationToken ct)
    {
        try
        {
            var task = call();
            var winner = await Task.WhenAny(task, Task.Delay(EInvoiceRules.ProviderTimeout, ct));
            if (winner != task)
                return new EInvoiceAdapterResult { Outcome = EInvoiceAdapterOutcome.Unknown, Message = "Quá 60 giây chưa có phản hồi", ResponsePayload = "timeout" };
            return await task;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Hoá đơn: bộ chuyển đổi ném ngoại lệ — coi là chưa rõ kết quả");
            return new EInvoiceAdapterResult { Outcome = EInvoiceAdapterOutcome.Unknown, Message = "Mất kết nối với nhà cung cấp", ResponsePayload = ex.GetType().Name };
        }
    }

    /// <summary>Ghi MỘT dòng <c>EInvoiceProviderLog</c> ở giao dịch RIÊNG (R-09-02-33: không bị huỷ khi giao dịch nghiệp vụ lùi; chỉ ghi thêm).</summary>
    private async Task WriteProviderLogAsync(int invoiceId, EInvoiceProviderLogAction action, string? requestId, int? attemptNo, string? requestPayload, string? responsePayload, bool isSuccess, CancellationToken ct)
        => await _transaction.ExecuteInTransactionAsync(async () =>
        {
            await _providerLogs.AddAsync(new EInvoiceProviderLog
            {
                EInvoiceId = invoiceId, Action = action, RequestId = requestId, AttemptNo = attemptNo, RequestPayload = requestPayload, ResponsePayload = responsePayload,
                IsSuccess = isSuccess, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
            }, ct);
            await WriteLogAsync(invoiceId, $"ProviderCall: {action} — {(isSuccess ? "thành công" : "không thành công")}", []);
            await _providerLogs.SaveChangesAsync(ct);
        }, cancellationToken: ct);

    /// <summary>Ghi thêm mã tham chiếu nhà cung cấp (R-09-02-32): cùng giá trị ⇒ bỏ qua; khác ⇒ từ chối + log ứng dụng; giao dịch riêng, TRƯỚC lệnh kế tiếp.</summary>
    private async Task WriteProviderRefsAsync(int invoiceId, IReadOnlyDictionary<string, string> refs, CancellationToken ct)
    {
        if (refs.Count == 0)
            return;
        await _transaction.ExecuteInTransactionAsync(async () =>
        {
            var existing = (await _providerRefs.GetAllAsync(x => x.EInvoiceId == invoiceId, ct)).ToDictionary(x => x.RefKey, x => x.RefValue);
            var added = 0;
            foreach (var (key, value) in refs)
            {
                if (existing.TryGetValue(key, out var old))
                {
                    if (!string.Equals(old, value, StringComparison.Ordinal))
                        _logger.LogWarning("Hoá đơn {InvoiceId}: bỏ qua mã tham chiếu {RefKey} khác giá trị đã ghi (chỉ ghi thêm)", invoiceId, key);
                    continue;
                }
                await _providerRefs.AddAsync(new EInvoiceProviderRef { EInvoiceId = invoiceId, RefKey = key, RefValue = value, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId }, ct);
                added++;
            }
            if (added == 0)
                return;
            await WriteLogAsync(invoiceId, $"Mã tham chiếu nhà cung cấp: ghi {added} mã tham chiếu", []);
            await _providerRefs.SaveChangesAsync(ct);
        }, cancellationToken: ct);
    }
}

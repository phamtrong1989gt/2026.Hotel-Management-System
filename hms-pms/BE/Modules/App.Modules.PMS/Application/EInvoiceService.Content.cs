using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Common;

namespace App.Modules.PMS.Application;

public partial class EInvoiceService
{
    private static readonly string[] PersonalFields = ["Tên người mua", "Mã số thuế người mua", "Địa chỉ người mua", "Số giấy tờ người mua", "Email người mua"];

    /// <summary>
    /// Dựng nội dung nháp từ bill (R-09-01-4…17, 32; R-09-03-9): GATE-10 kiểm sẵn + DC-16, ánh xạ mức thuế (MUC_THUE_CHUA_ANH_XA một thông báo), dòng + cảnh báo (dòng âm, thiếu mã hàng).
    /// Tham số: bill, gộp dòng, hoá đơn bỏ qua khi xét khoá / nháp khác, token. Trả về: nội dung. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<EInvoiceDraftContent> BuildContentAsync(IReadOnlyCollection<EInvoiceBillKey> keys, bool merge, bool groupRoom, IReadOnlyCollection<int> ignoreInvoiceIds, CancellationToken ct)
    {
        var bills = await _bills.LoadAsync(keys, ignoreInvoiceIds, ct);
        var content = new EInvoiceDraftContent { Bills = bills };
        content.Issues.AddRange(bills.SelectMany(x => x.Issues));
        var map = await _bills.TaxMapAsync(ct);
        var rows = await _bills.SourceRowsAsync(bills.Where(x => x.IsEligible), map, ct);
        content.Rows.AddRange(rows);
        var unmapped = rows.Where(x => x.TaxRateType is null).ToList();
        if (unmapped.Count > 0)
            content.Issues.Add(Issue(EInvoiceRules.CodeTaxUnmapped, EInvoiceRules.MsgTaxUnmapped(unmapped.Select(x => Math.Round(x.TaxRate, 3)).Distinct().Order(), unmapped.Count), EInvoiceIssueLevel.Block));
        content.Lines = EInvoiceLineBuilder.Build(rows, merge, groupRoom);
        var negative = content.Lines.Count(x => x.AmountBeforeTax + x.TaxAmount < 0);
        if (negative > 0)
            content.Issues.Add(Issue(EInvoiceRules.CodeNegativeLines, EInvoiceRules.MsgNegativeLines(negative), EInvoiceIssueLevel.Warn));
        content.Issues.AddRange(content.Lines.Where(x => string.IsNullOrEmpty(x.ItemCode))
            .Select(x => Issue(EInvoiceRules.CodeMissingItemCode, EInvoiceRules.MsgMissingItemCode(x.LineNo), EInvoiceIssueLevel.Warn)));
        return content;
    }

    /// <summary>Kiểm tổng hoá đơn thường (R-09-01-14, 18): &gt; 0 và |tổng| ≤ 9,999,999,999,999.</summary>
    private static EInvoiceIssueDTO? TotalIssue(decimal total, bool allowNonPositive)
    {
        if (Math.Abs(total) > EInvoiceRules.MaxTotalAmount)
            return Issue(EInvoiceRules.CodeTotalInvalid, EInvoiceRules.MsgTotalTooLarge, EInvoiceIssueLevel.Block);
        return !allowNonPositive && total <= 0 ? Issue(EInvoiceRules.CodeTotalInvalid, EInvoiceRules.MsgTotalNotPositive, EInvoiceIssueLevel.Block) : null;
    }

    /// <summary>
    /// Kiểm + chuẩn hoá người mua (R-09-01-19…28, 35, 36): cắt khoảng trắng; tên bắt buộc; đối tác bắt buộc MST + địa chỉ; có MST ⇒ có địa chỉ; loại giấy tờ chỉ khi có số, căn cước ≤ 12; email đúng dạng;
    /// nguồn 1 / 2 đối chiếu khách sạn (khác ⇒ HOTEL_MISMATCH), khách không còn / đã ẩn danh hoá ⇒ chặn; <paramref name="lockCustomer"/> ⇒ khoá chia sẻ hàng khách và đọc lại cờ trong khoá (TX-15).
    /// Trả về: (người mua đã chuẩn hoá, vướng). Tác dụng phụ: chỉ đọc (+ khoá khi yêu cầu).
    /// </summary>
    private async Task<(EInvoiceBuyerDTO Buyer, List<EInvoiceIssueDTO> Issues)> ValidateBuyerAsync(EInvoiceBuyerInput input, bool lockCustomer, TimeSpan timeout, CancellationToken ct)
    {
        var issues = new List<EInvoiceIssueDTO>();
        // Số nguyên ngoài miền enum (JSON gửi 99) không được lọt vào cột byte: vướng Chặn, rồi coi như Nhập tay / không loại giấy tờ để phần còn lại vẫn kiểm được.
        var enumInvalid = input.SourceType is { } rawSource && !Enum.IsDefined(rawSource) || input.IdType is { } rawIdType && !Enum.IsDefined(rawIdType);
        var source = input.SourceType is { } definedSource && Enum.IsDefined(definedSource) ? definedSource : EInvoiceBuyerSourceType.Manual;
        var idType = input.IdType is { } definedIdType && Enum.IsDefined(definedIdType) ? definedIdType : (EInvoiceBuyerIdType?)null;
        var buyer = new EInvoiceBuyerDTO
        {
            SourceType = source,
            SourceId = source == EInvoiceBuyerSourceType.Manual ? null : input.SourceId,
            Name = input.Name?.Trim() ?? string.Empty,
            TaxCode = Clean(input.TaxCode),
            Address = Clean(input.Address),
            IdCard = Clean(input.IdCard),
            BudgetUnitCode = Clean(input.BudgetUnitCode),
            Email = Clean(input.Email),
            Kind = input.Kind is { } kind && Enum.IsDefined(kind) ? kind : null,
            NationalityId = input.NationalityId,
            IdType = idType,
        };
        var foreigner = idType == EInvoiceBuyerIdType.Passport;
        EInvoiceBuyerRules.Normalize(buyer);
        if (buyer.IdCard is null)
            buyer.IdType = null;
        source = buyer.SourceType;

        if (enumInvalid)
            issues.Add(Issue(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgBuyerEnumInvalid, EInvoiceIssueLevel.Block));
        if (buyer.Name.Length == 0)
            issues.Add(Issue(EInvoiceRules.CodeRequired, EInvoiceRules.MsgBuyerNameRequired, EInvoiceIssueLevel.Block));
        if (source != EInvoiceBuyerSourceType.Manual)
        {
            if (buyer.SourceId is not { } sourceId)
                issues.Add(Issue(EInvoiceRules.CodeRequired, source == EInvoiceBuyerSourceType.Partner ? "Hãy chọn đối tác làm người mua" : "Hãy chọn khách làm người mua", EInvoiceIssueLevel.Block));
            else if (source == EInvoiceBuyerSourceType.Partner)
                issues.AddRange(await PartnerIssuesAsync(sourceId, ct));
            else
                issues.AddRange(await CustomerIssuesAsync(sourceId, lockCustomer, timeout, ct));
        }
        if (source == EInvoiceBuyerSourceType.Partner && (buyer.TaxCode is null || buyer.Address is null))
        {
            var missing = string.Join(", ", new[] { buyer.TaxCode is null ? "mã số thuế" : null, buyer.Address is null ? "địa chỉ" : null }.Where(x => x is not null));
            issues.Add(Issue(EInvoiceRules.CodePartnerIncomplete, $"{EInvoiceRules.MsgPartnerIncomplete} (thiếu {missing})", EInvoiceIssueLevel.Block));
        }
        else if (buyer.TaxCode is not null && buyer.Address is null)
        {
            issues.Add(Issue(EInvoiceRules.CodeTaxCodeNoAddress, EInvoiceRules.MsgTaxCodeNoAddress, EInvoiceIssueLevel.Block));
        }
        if (!EInvoiceLineBuilder.IsTaxCodeFormatOk(buyer.TaxCode))
            issues.Add(Issue(EInvoiceRules.CodeTaxCodeFormat, "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra", EInvoiceIssueLevel.Warn));
        if (buyer.IdType == EInvoiceBuyerIdType.CitizenId && buyer.IdCard!.Length > 12)
            issues.Add(Issue(EInvoiceRules.CodeLength, EInvoiceRules.MsgCitizenIdTooLong, EInvoiceIssueLevel.Block));
        if (buyer.Email is not null && !IsEmail(buyer.Email))
            issues.Add(Issue(EInvoiceRules.CodeLength, "Email người mua không đúng định dạng", EInvoiceIssueLevel.Block));
        if (buyer.BudgetUnitCode is not null && !buyer.BudgetUnitCode.All(char.IsLetterOrDigit))
            issues.Add(Issue(EInvoiceRules.CodeLength, "Mã đơn vị quan hệ ngân sách chỉ gồm chữ và số, tối đa 7 ký tự", EInvoiceIssueLevel.Block));
        issues.AddRange(EInvoiceBuyerRules.Check(buyer.Kind, source, buyer.TaxCode, buyer.Address, buyer.IdCard, buyer.Kind == EInvoiceBuyerKind.Individual && foreigner, buyer.BudgetUnitCode, buyer.NationalityId));
        if (buyer.NationalityId is { } nationalityId)
        {
            buyer.Nationality = (await CustomerLookups.NationalityNamesAsync(_nationalities, [nationalityId], ct)).GetValueOrDefault(nationalityId);
            if (buyer.Nationality is null)
                issues.Add(Issue(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgNationalityInvalid, EInvoiceIssueLevel.Block));
        }
        return (buyer, issues);
    }

    /// <summary>Kiểm tra đối tác (bên mua) còn dùng được cho hoá đơn.</summary>
    private async Task<List<EInvoiceIssueDTO>> PartnerIssuesAsync(int partnerId, CancellationToken ct)
    {
        try
        {
            var partner = await _partners.GetByIdAsync(partnerId, cancellationToken: ct);
            return partner is null ? [Issue(EInvoiceRules.CodeBuyerNotFound, EInvoiceRules.MsgBuyerNotFound, EInvoiceIssueLevel.Block)] : [];
        }
        catch (HotelAccessDeniedException)
        {
            return [Issue(EInvoiceRules.CodeHotelMismatch, EInvoiceRules.MsgBuyerHotelMismatch, EInvoiceIssueLevel.Block)];   // R-09-01-36
        }
    }

    /// <summary>Kiểm tra khách lẻ (bên mua) còn dùng được cho hoá đơn; khoá dòng khi được yêu cầu.</summary>
    private async Task<List<EInvoiceIssueDTO>> CustomerIssuesAsync(int customerId, bool lockCustomer, TimeSpan timeout, CancellationToken ct)
    {
        try
        {
            if (lockCustomer && !await _rowLock.LockCustomerSharedAsync(customerId, timeout, ct))
                return [Issue(EInvoiceRules.CodeBuyerNotFound, EInvoiceRules.MsgBuyerNotFound, EInvoiceIssueLevel.Block)];
            var flags = (await _customers.SearchAsync(x => x.Id == customerId, select: x => new { x.Id, x.IsAnonymized }, cancellationToken: ct)).FirstOrDefault();
            if (flags is null)
            {
                await _customers.RequireSameHotelAsync(customerId, ct);   // khác khách sạn ⇒ 403 (R-09-01-36); không còn ⇒ HotelReferenceNotFoundException
                return [Issue(EInvoiceRules.CodeBuyerNotFound, EInvoiceRules.MsgBuyerNotFound, EInvoiceIssueLevel.Block)];
            }
            return flags.IsAnonymized ? [Issue(EInvoiceRules.CodeBuyerAnonymized, EInvoiceRules.MsgBuyerAnonymized, EInvoiceIssueLevel.Block)] : [];
        }
        catch (HotelAccessDeniedException)
        {
            return [Issue(EInvoiceRules.CodeHotelMismatch, EInvoiceRules.MsgBuyerHotelMismatch, EInvoiceIssueLevel.Block)];
        }
        catch (HotelReferenceNotFoundException)
        {
            return [Issue(EInvoiceRules.CodeBuyerNotFound, EInvoiceRules.MsgBuyerNotFound, EInvoiceIssueLevel.Block)];   // R-09-01-35: khách đã xoá ở MOD-03
        }
    }

    /// <summary>Chép người mua đã chuẩn hoá vào hoá đơn; đổi nguồn thì xoá toàn bộ cột cũ rồi chép lại (R-09-01-28); nhập lại người mua xoá cờ che (R-09-01-42).</summary>
    private static void ApplyBuyer(EInvoice invoice, EInvoiceBuyerDTO buyer)
    {
        invoice.BuyerSourceType = (byte)buyer.SourceType;
        invoice.BuyerSourceId = buyer.SourceId;
        invoice.BuyerName = buyer.Name;
        invoice.BuyerTaxCode = buyer.TaxCode;
        invoice.BuyerAddress = buyer.Address;
        invoice.BuyerIdCard = buyer.IdCard;
        invoice.BuyerIdType = buyer.IdType is { } t ? (byte)t : null;
        invoice.BuyerBudgetUnitCode = buyer.BudgetUnitCode;
        invoice.BuyerEmail = buyer.Email;
        invoice.BuyerKind = buyer.Kind is { } kind ? (byte)kind : null;
        invoice.BuyerNationalityId = buyer.NationalityId;
        invoice.BuyerNationality = buyer.Nationality;
        invoice.BuyerPersonalDataCleared = false;
    }

    /// <summary>Ghi lại các cột tổng của hoá đơn từ dòng (R-09-01-17, 18).</summary>
    private static void ApplyTotals(EInvoice invoice, IReadOnlyCollection<EInvoiceBuiltLine> lines)
    {
        invoice.TotalAmountBeforeTax = lines.Sum(x => x.AmountBeforeTax);
        invoice.TotalTaxAmount = lines.Sum(x => x.TaxAmount);
        invoice.TotalAmount = invoice.TotalAmountBeforeTax + invoice.TotalTaxAmount;
        invoice.AmountInWords = EInvoiceMath.AmountInWords(invoice.TotalAmount);
    }

    /// <summary>
    /// Ghi lại MỌI dòng con của nháp trong giao dịch đang mở (R-09-01-33, 38): xoá dòng / nguồn / bill / tổng hợp thuế cũ (lưu) rồi thêm mới — dòng trước (lấy Id) rồi nguồn dòng gộp, bill (<c>IsLocked</c> false), tổng hợp thuế.
    /// Không chạm hoá đơn từ Signed (R-09-02-40). Tác dụng phụ: nhiều lần lưu trong giao dịch.
    /// </summary>
    private async Task WriteContentAsync(EInvoice invoice, IReadOnlyCollection<EInvoiceBuiltLine> lines, IReadOnlyCollection<EInvoiceBillKey> bills, CancellationToken ct)
    {
        var invoiceId = invoice.Id;
        foreach (var row in await _itemSources.SearchAsync(false, x => x.EInvoiceId == invoiceId, cancellationToken: ct))
            _itemSources.Delete(row);
        foreach (var row in await _items.SearchAsync(false, x => x.EInvoiceId == invoiceId, cancellationToken: ct))
            _items.Delete(row);
        foreach (var row in await _invoiceBills.SearchAsync(false, x => x.EInvoiceId == invoiceId, cancellationToken: ct))
            _invoiceBills.Delete(row);
        foreach (var row in await _taxSummaries.SearchAsync(false, x => x.EInvoiceId == invoiceId, cancellationToken: ct))
            _taxSummaries.Delete(row);
        await _items.SaveChangesAsync(ct);

        var now = AppClock.Now;
        var user = _currentUser.UserId;
        var entities = lines.Select(x => (Line: x, Item: new EInvoiceItem
        {
            EInvoiceId = invoiceId, LineNo = x.LineNo, Description = x.Description, ItemCode = x.ItemCode, Unit = x.Unit, Quantity = x.Quantity, UnitPrice = x.UnitPrice,
            AmountBeforeTax = x.AmountBeforeTax, TaxRateType = x.TaxRateType, TaxAmount = x.TaxAmount, TransactionId = x.TransactionId, IsDiscountLine = x.IsDiscountLine, CreatedDate = now, CreatedUser = user,
        })).ToList();
        if (entities.Count > 0)
        {
            await _items.AddRangeAsync(entities.Select(x => x.Item).ToList(), ct);
            await _items.SaveChangesAsync(ct);
        }
        var sources = entities.SelectMany(x => x.Line.Sources.Select(s => new EInvoiceItemSource
        {
            EInvoiceId = invoiceId, EInvoiceItemId = x.Item.Id, TransactionId = s.TransactionId, Quantity = s.Quantity, AmountBeforeTax = s.AmountBeforeTax, TaxAmount = s.TaxAmount, CreatedDate = now, CreatedUser = user,
        })).ToList();
        if (sources.Count > 0)
            await _itemSources.AddRangeAsync(sources, ct);
        var billRows = bills.Distinct().Select(x => new EInvoiceReservation { EInvoiceId = invoiceId, ReservationId = x.ReservationId, FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page, IsLocked = false }).ToList();
        if (billRows.Count > 0)
            await _invoiceBills.AddRangeAsync(billRows, ct);
        var summaries = EInvoiceLineBuilder.Summarize(lines)
            .Select(x => new EInvoiceTaxSummary { EInvoiceId = invoiceId, TaxRateType = x.TaxRateType, TotalAmountBeforeTax = x.BeforeTax, TotalTaxAmount = x.Tax }).ToList();
        if (summaries.Count > 0)
            await _taxSummaries.AddRangeAsync(summaries, ct);
        await _items.SaveChangesAsync(ct);
    }

    /// <summary>Dòng nhật ký đổi người mua: năm cột cá nhân chỉ «Tên trường: đã đổi» (R-09-01-53); nguồn / mã nguồn / loại giấy tờ / mã ngân sách «cũ → mới».</summary>
    private static List<string> BuyerChangeLines(EInvoice before, EInvoice after)
    {
        var lines = new List<string>();
        var pairs = new (string Field, string? Old, string? New)[]
        {
            (PersonalFields[0], before.BuyerName, after.BuyerName),
            (PersonalFields[1], before.BuyerTaxCode, after.BuyerTaxCode),
            (PersonalFields[2], before.BuyerAddress, after.BuyerAddress),
            (PersonalFields[3], before.BuyerIdCard, after.BuyerIdCard),
            (PersonalFields[4], before.BuyerEmail, after.BuyerEmail),
        };
        lines.AddRange(pairs.Where(x => !string.Equals(x.Old, x.New, StringComparison.Ordinal)).Select(x => $"{x.Field}: đã đổi"));
        if (before.BuyerSourceType != after.BuyerSourceType)
            lines.Add($"Nguồn người mua: {((EInvoiceBuyerSourceType)before.BuyerSourceType).ToDisplayName()} → {((EInvoiceBuyerSourceType)after.BuyerSourceType).ToDisplayName()}");
        if (before.BuyerSourceId != after.BuyerSourceId)
            lines.Add($"Mã người mua: {before.BuyerSourceId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? ChangeLogText.Empty} → {after.BuyerSourceId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? ChangeLogText.Empty}");
        if (before.BuyerIdType != after.BuyerIdType)
            lines.Add($"Loại giấy tờ người mua: {IdTypeText(before.BuyerIdType)} → {IdTypeText(after.BuyerIdType)}");
        if (!string.Equals(before.BuyerBudgetUnitCode, after.BuyerBudgetUnitCode, StringComparison.Ordinal))
            lines.Add($"Mã đơn vị quan hệ ngân sách: {ChangeLogText.Quote(before.BuyerBudgetUnitCode, 20)} → {ChangeLogText.Quote(after.BuyerBudgetUnitCode, 20)}");
        if (before.BuyerKind != after.BuyerKind)
            lines.Add($"Kiểu người mua: {KindText(before.BuyerKind)} → {KindText(after.BuyerKind)}");
        if (before.BuyerNationalityId != after.BuyerNationalityId)
            lines.Add("Quốc tịch người mua: đã đổi");
        return lines;
    }

    /// <summary>Bản chụp các cột người mua (so trước / sau khi sửa).</summary>
    private static EInvoice BuyerSnapshot(EInvoice source) => new()
    {
        BuyerName = source.BuyerName, BuyerTaxCode = source.BuyerTaxCode, BuyerAddress = source.BuyerAddress, BuyerIdCard = source.BuyerIdCard, BuyerIdType = source.BuyerIdType,
        BuyerBudgetUnitCode = source.BuyerBudgetUnitCode, BuyerEmail = source.BuyerEmail, BuyerSourceType = source.BuyerSourceType, BuyerSourceId = source.BuyerSourceId,
        InvoiceType = source.InvoiceType, PaymentMethod = source.PaymentMethod, HasTaxAuthorityCode = source.HasTaxAuthorityCode, LinesMerged = source.LinesMerged,
        BuyerKind = source.BuyerKind, BuyerNationalityId = source.BuyerNationalityId, RoomNightsGrouped = source.RoomNightsGrouped, LinesAdjusted = source.LinesAdjusted,
    };

    /// <summary>Tên hiển thị của kiểu người mua cho nhật ký thay đổi.</summary>
    private static string KindText(byte? value) => value is { } v ? ((EInvoiceBuyerKind)v).ToDisplayName() : ChangeLogText.Empty;

    /// <summary>Dòng đã lưu (kèm nguồn) dưới dạng dòng dựng — nền của điều chỉnh tay.</summary>
    private static List<EInvoiceBuiltLine> StoredLines(IEnumerable<EInvoiceItem> items, IEnumerable<EInvoiceItemSource> sources)
    {
        var byItem = sources.ToLookup(x => x.EInvoiceItemId);
        return items.OrderBy(x => x.LineNo).Select(x => new EInvoiceBuiltLine
        {
            LineNo = x.LineNo, Description = x.Description, ItemCode = x.ItemCode, Unit = x.Unit, Quantity = x.Quantity, UnitPrice = x.UnitPrice, AmountBeforeTax = x.AmountBeforeTax,
            TaxRateType = x.TaxRateType, TaxAmount = x.TaxAmount, TransactionId = x.TransactionId, IsDiscountLine = x.IsDiscountLine,
            Sources = byItem[x.Id].Select(s => new EInvoiceBuiltSource(s.TransactionId, s.Quantity, s.AmountBeforeTax, s.TaxAmount)).ToList(),
        }).ToList();
    }

    /// <summary>Tên hiển thị của loại giấy tờ bên mua cho nhật ký thay đổi.</summary>
    private static string IdTypeText(byte? value) => value is { } v ? ((EInvoiceBuyerIdType)v).ToDisplayName() : ChangeLogText.Empty;

    /// <summary>Cắt khoảng trắng; chuỗi rỗng thành null.</summary>
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Kiểm tra định dạng thư điện tử.</summary>
    private static bool IsEmail(string value)
    {
        var at = value.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0 || at != value.LastIndexOf('@'))
            return false;
        var domain = value[(at + 1)..];
        var dot = domain.IndexOf('.', StringComparison.Ordinal);
        return dot > 0 && dot < domain.Length - 1 && !value.Any(char.IsWhiteSpace);
    }

    /// <summary>Khoá hoá đơn lẻ từ dữ liệu nhập.</summary>
    private static List<EInvoiceBillKey> Keys(IEnumerable<EInvoiceBillInput>? bills)
        => (bills ?? []).Where(x => x.ReservationId is not null && x.Page is not null)
            .Select(x => new EInvoiceBillKey(x.ReservationId!.Value, x.FolioReservationRoomId, x.Page!.Value)).Distinct().ToList();

    /// <summary>Khoá hoá đơn lẻ từ các dòng giữ chỗ.</summary>
    private static List<EInvoiceBillKey> Keys(IEnumerable<EInvoiceReservation> rows)
        => rows.Select(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page)).Distinct().ToList();

    /// <summary>Chuyển dòng đã dựng sang DTO dòng hoá đơn.</summary>
    private static EInvoiceLineDTO ToLineDto(EInvoiceBuiltLine x) => new()
    {
        LineNo = x.LineNo, Description = x.Description, ItemCode = x.ItemCode, Unit = x.Unit, Quantity = x.Quantity, UnitPrice = x.UnitPrice, AmountBeforeTax = x.AmountBeforeTax,
        TaxRateType = x.TaxRateType, TaxAmount = x.TaxAmount, TransactionId = x.TransactionId, IsDiscountLine = x.IsDiscountLine, SourceCount = x.Sources.Count,
        SourceTransactionIds = EInvoiceLineAdjuster.SourceIds(x),
    };
}

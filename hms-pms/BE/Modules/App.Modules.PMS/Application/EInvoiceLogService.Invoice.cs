using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class EInvoiceLogService
{
    private static readonly string[] _sortableFields = ["CreatedDate", "InvoiceDate", "LegalInvoiceDate", "TotalAmount", "InvoiceNumber", "Id"];

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-4…12, 43: mọi trạng thái của khách sạn, CreatedDate giảm, lọc / sắp / trang ở máy chủ (DC-14); NightCheckFilter dùng CHUNG điều kiện NA-30 (R-09-06-11). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<EInvoiceLogListItemDTO>>> SearchPagedAsync(EInvoiceLogSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var (predicate, error) = await PredicateAsync(command, ct);
            if (error is not null)
                return Reject<List<EInvoiceLogListItemDTO>>(error);
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, EInvoiceLogRules.DefaultPageSize, EInvoiceLogRules.MaxPageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var page = await _invoices.SearchPagedAsync(pageIndex, pageSize, predicate,
                q => !string.IsNullOrEmpty(sortBy) ? q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id) : q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var items = await ToListItemsAsync(page.Data ?? [], ct);
            return APIResponse<List<EInvoiceLogListItemDTO>>.CreatePaged(items, page.Total, page.PageSize > 0 ? page.PageSize : pageSize, page.PageIndex > 0 ? page.PageIndex : pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceLogListItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-41: đếm theo khách sạn, KHÔNG theo bộ lọc khác; truy vấn đếm riêng (không tải danh sách). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EInvoiceStatus>>>> Count(CancellationToken ct = default)
    {
        try
        {
            var counts = await _invoices.CountByStatusAsync(x => x.Id > 0, ct);
            return APIResponseWith<List<StatusCountDTO<EInvoiceStatus>>>.StatusOk(StatusCountBuilder.BuildAllValues(counts));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EInvoiceStatus>>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-9 (thẻ quá hạn lưu, đếm tại CSDL), R-09-06-10 (ngày D mặc định từ VW-01). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<EInvoiceLogContextDTO>> GetContext(CancellationToken ct = default)
    {
        try
        {
            var years = await RetentionYearsAsync(ct);
            var cutoff = RetentionCutoff(years);
            var day = (await _timeSystem.GetAsync(ct))?.Date.Date;
            return APIResponseWith<EInvoiceLogContextDTO>.StatusOk(new EInvoiceLogContextDTO
            {
                SystemDate = day, RetentionYears = years,
                RetentionExpiredCount = await _invoices.CountAsync(x => x.LegalInvoiceDate != null && x.LegalInvoiceDate < cutoff, ct),
                NightCheckFilter = EInvoiceNightCheckFilter.None, NightCheckDate = day, SignedFrom = day, SignedTo = day?.AddDays(1),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceLogContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-13…20, 43; R-09-06-1 (khách sạn khác ⇒ «Dữ liệu không tồn tại»). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<EInvoiceLogDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct);
            if (invoice is null)
                return Reject<EInvoiceLogDetailDTO>(EInvoiceLogRules.MsgNotFound);
            var detail = await _invoiceService.GetById(id, ct);
            if (!detail.Status || detail.Data is null)
                return Reject<EInvoiceLogDetailDTO>(string.IsNullOrEmpty(detail.Message) ? EInvoiceLogRules.MsgNotFound : detail.Message);

            var items = await _items.SearchAsync(x => x.EInvoiceId == id, select: x => new { x.Id, x.LineNo }, cancellationToken: ct);
            var lineNos = items.ToDictionary(x => x.Id, x => x.LineNo);
            var sources = await _itemSources.GetAllAsync(x => x.EInvoiceId == id, ct);
            var refs = await _providerRefs.GetAllAsync(x => x.EInvoiceId == id, ct);
            var dto = new EInvoiceLogDetailDTO
            {
                Invoice = detail.Data,
                Sources = sources.OrderBy(x => lineNos.GetValueOrDefault(x.EInvoiceItemId)).ThenBy(x => x.TransactionId).Select(x => new EInvoiceLineSourceDTO
                {
                    LineNo = lineNos.GetValueOrDefault(x.EInvoiceItemId), TransactionId = x.TransactionId, Quantity = x.Quantity, AmountBeforeTax = x.AmountBeforeTax, TaxAmount = x.TaxAmount,
                }).ToList(),
                ProviderRefs = refs.OrderBy(x => x.Id).Select(x => new EInvoiceProviderRefDTO { RefKey = x.RefKey, RefValue = x.RefValue, CreatedDate = x.CreatedDate }).ToList(),
                History = await HistoryAsync(invoice, ct),
                NeedsTechnicalSupport = invoice.Status == EInvoiceStatus.Adjusted,
            };
            if (dto.NeedsTechnicalSupport)
                dto.Notices.Add(EInvoiceLogRules.MsgTechnicalSupport);
            if (string.Equals(invoice.ProviderCode, EInvoiceProviderAdapters.Fast, StringComparison.OrdinalIgnoreCase)
                && invoice.Status is EInvoiceStatus.Issued or EInvoiceStatus.Adjusted or EInvoiceStatus.Replaced or EInvoiceStatus.Cancelled
                && !string.IsNullOrEmpty(invoice.InvoiceNumber) && string.IsNullOrWhiteSpace(invoice.LookupCode))
                dto.Notices.Add(EInvoiceLogRules.MsgFastLookupMissing);
            return APIResponseWith<EInvoiceLogDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) when (ex is Domain.HotelScope.HotelAccessDeniedException or Domain.HotelScope.HotelReferenceNotFoundException)
        {
            return Reject<EInvoiceLogDetailDTO>(EInvoiceLogRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceLogDetailDTO>(ex); }
    }

    /// <summary>Lịch sử trạng thái dựng từ cột (R-09-06-15): lập nháp → ký → phát hành → huỷ; tên người theo R-09-06-12.</summary>
    private async Task<List<EInvoiceStatusHistoryDTO>> HistoryAsync(EInvoice invoice, CancellationToken ct)
    {
        var steps = new List<EInvoiceStatusHistoryDTO> { new() { Step = EInvoiceLogRules.StepCreated, At = invoice.CreatedDate, UserId = invoice.CreatedUser } };
        if (invoice.SignedAt is not null)
            steps.Add(new() { Step = EInvoiceLogRules.StepSigned, At = invoice.SignedAt, UserId = invoice.SignedBy });
        if (invoice.IssuedAt is not null)
            steps.Add(new() { Step = EInvoiceLogRules.StepIssued, At = invoice.IssuedAt, UserId = invoice.IssuedBy });
        if (invoice.CancelledAt is not null)
            steps.Add(new() { Step = EInvoiceLogRules.StepCancelled, At = invoice.CancelledAt, UserId = invoice.CancelledBy, Note = invoice.CancelReason, AgreementRef = invoice.RelationAgreementRef, AgreementDate = invoice.RelationAgreementDate });

        var names = await UserNamesAsync(steps.Where(x => x.UserId is not null).Select(x => x.UserId!.Value), ct);
        foreach (var step in steps.Where(x => x.UserId is not null))
            step.UserName = names.GetValueOrDefault(step.UserId!.Value);
        return steps;
    }

    /// <summary>Bộ lọc danh sách (R-09-06-6…11); trả câu lỗi khi khoảng ngày sai (DATE_RANGE_INVALID).</summary>
    private async Task<(Expression<Func<EInvoice, bool>> Predicate, string? Error)> PredicateAsync(EInvoiceLogSearchPagedCommand c, CancellationToken ct)
    {
        Expression<Func<EInvoice, bool>> none = x => false;
        if ((c.InvoiceDateFrom is { } f && c.InvoiceDateTo is { } t && f.Date > t.Date) || (c.SignedFrom is { } sf && c.SignedTo is { } st && sf > st))
            return (none, EInvoiceLogRules.MsgDateRange);

        var statuses = c.Status.Distinct().ToList();
        var number = c.InvoiceNumber?.Trim();
        var buyer = c.Buyer?.Trim();
        List<int>? ids = null;
        if (!string.IsNullOrWhiteSpace(c.BookingReference))
        {
            var reference = c.BookingReference.Trim();
            var reservationIds = await _reservations.SearchAsync(x => x.BookingReference.StartsWith(reference), select: x => x.Id, cancellationToken: ct);
            ids = reservationIds.Count == 0 ? [] : (await _invoiceBills.SearchAsync(x => reservationIds.Contains(x.ReservationId), select: x => x.EInvoiceId, cancellationToken: ct)).Distinct().ToList();
        }

        DateTime? signedCutoff = null;
        var night = c.NightCheckFilter ?? EInvoiceNightCheckFilter.None;
        if (night != EInvoiceNightCheckFilter.None)
        {
            var day = (c.NightCheckDate ?? (await _timeSystem.GetAsync(ct))?.Date ?? AppClock.Now).Date;
            if (night == EInvoiceNightCheckFilter.SignedNotIssued)
                signedCutoff = EInvoiceNightCheckQuery.SignedCutoff(AppClock.Now);
            else
            {
                var nightIds = night == EInvoiceNightCheckFilter.SourceMismatch
                    ? (await _nightCheck.SourceMismatchesAsync(c.SignedFrom ?? day, c.SignedTo ?? day.AddDays(1), ct)).Select(x => x.Id).ToList()
                    : (await _nightCheck.DraftsOfCompletedOrdersAsync(DateOnly.FromDateTime(day), ct)).Keys.ToList();
                ids = ids is null ? nightIds : ids.Intersect(nightIds).ToList();
            }
        }

        DateOnly? retentionCutoff = c.RetentionExpired == true ? RetentionCutoff(await RetentionYearsAsync(ct)) : null;
        var from = c.InvoiceDateFrom?.Date;
        var to = c.InvoiceDateTo?.Date.AddDays(1);
        var type = c.InvoiceType is { } it ? (byte)it : (byte?)null;
        var environment = c.ProviderEnvironment;
        var cancelledBy = c.CancelledBy;
        return (x => (statuses.Count == 0 || statuses.Contains(x.Status))
            && (string.IsNullOrEmpty(number) || (x.InvoiceNumber != null && x.InvoiceNumber.Contains(number)))
            && (string.IsNullOrEmpty(buyer) || x.BuyerName.Contains(buyer) || (x.BuyerTaxCode != null && x.BuyerTaxCode.Contains(buyer)))
            && (ids == null || ids.Contains(x.Id))
            && (from == null || x.InvoiceDate >= from) && (to == null || x.InvoiceDate < to)
            && (type == null || x.InvoiceType == type)
            && (cancelledBy == null || x.CancelledBy == cancelledBy)
            && (environment == null || x.ProviderEnvironment == environment)
            && (retentionCutoff == null || (x.LegalInvoiceDate != null && x.LegalInvoiceDate < retentionCutoff))
            && (signedCutoff == null || (x.Status == EInvoiceStatus.Signed && x.SignedAt != null && x.SignedAt < signedCutoff)), null);
    }

    /// <summary>Dòng danh sách: số đơn / bill, quan hệ, tên người huỷ, cờ quá hạn lưu — mỗi loại MỘT lần đọc cho cả trang.</summary>
    private async Task<List<EInvoiceLogListItemDTO>> ToListItemsAsync(List<EInvoice> invoices, CancellationToken ct)
    {
        if (invoices.Count == 0)
            return [];
        var ids = invoices.Select(x => x.Id).ToList();
        var bills = await _invoiceBills.SearchAsync(x => ids.Contains(x.EInvoiceId), select: x => new { x.EInvoiceId, x.ReservationId }, cancellationToken: ct);
        var relatedIds = invoices.Where(x => x.RelatedInvoiceId is not null).Select(x => x.RelatedInvoiceId!.Value).Distinct().ToList();
        var related = relatedIds.Count == 0 ? new Dictionary<int, string?>()
            : (await _invoices.SearchAsync(x => relatedIds.Contains(x.Id), select: x => new { x.Id, x.InvoiceNumber }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.InvoiceNumber);
        var names = await UserNamesAsync(invoices.Where(x => x.CancelledBy is not null).Select(x => x.CancelledBy!.Value), ct);
        var cutoff = RetentionCutoff(await RetentionYearsAsync(ct));
        return invoices.Select(x =>
        {
            var own = bills.Where(b => b.EInvoiceId == x.Id).ToList();
            return new EInvoiceLogListItemDTO
            {
                Id = x.Id, DisplayNumber = EInvoiceRules.DisplayNumber(x.InvoiceNumber, x.Id), InvoiceNumber = x.InvoiceNumber, TemplateNo = x.TemplateNo, SeriesSymbol = x.SeriesSymbol,
                Status = x.Status, InvoiceType = (EInvoiceType)x.InvoiceType, InvoiceDate = x.InvoiceDate, LegalInvoiceDate = x.LegalInvoiceDate, BuyerName = x.BuyerName, BuyerTaxCode = x.BuyerTaxCode,
                OrderCount = own.Select(b => b.ReservationId).Distinct().Count(), BillCount = own.Count, TotalAmount = x.TotalAmount,
                RelatedInvoiceId = x.RelatedInvoiceId, RelationType = x.RelationType is { } r ? (EInvoiceRelationType)r : null,
                RelationText = x.RelationType is { } rt && x.RelatedInvoiceId is { } rid ? $"{((EInvoiceRelationType)rt).ToDisplayName()} {EInvoiceRules.DisplayNumber(related.GetValueOrDefault(rid), rid)}" : null,
                CancelledBy = x.CancelledBy, CancelledByName = x.CancelledBy is { } cb ? names.GetValueOrDefault(cb) : null, ProviderEnvironment = x.ProviderEnvironment,
                RetentionExpired = x.LegalInvoiceDate is { } legal && legal < cutoff, CreatedDate = x.CreatedDate,
            };
        }).ToList();
    }
}

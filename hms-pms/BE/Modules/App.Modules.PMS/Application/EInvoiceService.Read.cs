using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

public partial class EInvoiceService
{
    private static readonly string[] _sortableFields = ["CreatedDate", "InvoiceDate", "LegalInvoiceDate", "TotalAmount", "InvoiceNumber", "Id"];

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-55 (M1), R-09-02-39 (M6), R-09-03-19 (M8): nhóm trạng thái theo View, lọc / sắp / đếm ở máy chủ (DC-14). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<EInvoiceListItemDTO>>> SearchPagedAsync(EInvoiceSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReferenceFilterTooShort(command))
                return APIResponseWith<List<EInvoiceListItemDTO>>.WithMessage(false, EInvoiceRules.MsgBookingReferenceTooShort, nameof(command.BookingReference));
            var view = command.View ?? EInvoiceListView.Draft;
            var predicate = await PredicateAsync(command, withStatus: true, ct);
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, EInvoiceRules.DefaultPageSize, EInvoiceRules.MaxPageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var page = await _invoices.SearchPagedAsync(pageIndex, pageSize, predicate,
                q => !string.IsNullOrEmpty(sortBy) ? q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id)
                    : view switch
                    {
                        EInvoiceListView.Sign => q.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id),
                        EInvoiceListView.Issued => q.OrderByDescending(x => x.LegalInvoiceDate).ThenByDescending(x => x.Id),
                        _ => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id),
                    },
                cancellationToken: ct);
            var items = await ToListItemsAsync(page.Data ?? [], ct);
            return APIResponse<List<EInvoiceListItemDTO>>.CreatePaged(items, page.Total, page.PageSize > 0 ? page.PageSize : pageSize, page.PageIndex > 0 ? page.PageIndex : pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceListItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chip theo MỌI bộ lọc TRỪ trạng thái, trong tập trạng thái của View (StatusCountBuilder). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EInvoiceStatus>>>> Count(EInvoiceSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReferenceFilterTooShort(command))
                return APIResponseWith<List<StatusCountDTO<EInvoiceStatus>>>.WithMessage(false, EInvoiceRules.MsgBookingReferenceTooShort, nameof(command.BookingReference));
            var counts = await _invoices.CountByStatusAsync(await PredicateAsync(command, withStatus: false, ct), ct);
            var chips = StatusCountBuilder.Build(counts, ViewStatuses(command.View ?? EInvoiceListView.Draft), includeUnlisted: false);
            return APIResponseWith<List<StatusCountDTO<EInvoiceStatus>>>.StatusOk(chips);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EInvoiceStatus>>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-57, R-09-02-14, R-09-02-35; DEV CHỐT 2 (khả năng bộ chuyển đổi). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<EInvoiceContextDTO>> GetContext(CancellationToken ct = default)
    {
        try
        {
            var settings = await SettingsAsync(ct);
            var day = await _timeSystem.GetAsync(ct);
            var config = await ActiveConfigAsync(ct);
            var (adapter, problem) = ResolveAdapter(config);
            var dto = new EInvoiceContextDTO
            {
                SystemDate = day?.Date,
                MaxLinesPerInvoice = settings.MaxLinesPerInvoice,
                MaxOrdersPerInvoice = settings.MaxOrdersPerInvoice,
                LateInvoiceWarnDays = settings.LateInvoiceWarnDays,
                MaxIssueAttempts = settings.MaxIssueAttempts,
                HasActiveConfig = config is not null,
                ProviderConfigId = config?.Id,
                ProviderCode = config?.ProviderCode,
                IsTestEnvironment = config is not null && config.EnvironmentLabel != EInvoiceEnvironment.That,
                HasAdapter = adapter is not null,
                IsOneStep = adapter?.Capabilities.IssueMode == EInvoiceIssueMode.OneStep,
                SupportsPreviewDraft = adapter?.Capabilities.SupportsPreviewDraft == true,
                SupportsQuery = adapter?.Capabilities.SupportsQuery == true,
                SupportsCancel = adapter?.Capabilities.SupportsCancel == true,
                SupportsAdjust = adapter?.Capabilities.SupportsAdjust == true,
                SupportsReplace = adapter?.Capabilities.SupportsReplace == true,
            };
            if (config is null)
                dto.Warnings.Add("Khách sạn chưa cấu hình nhà cung cấp hoá đơn điện tử; lập được nháp nhưng chưa ký và phát hành được");
            else if (problem is not null)
                dto.Warnings.Add(problem.Message);
            if (dto.IsTestEnvironment)
                dto.Warnings.Add("Cấu hình nhà cung cấp đang ở chế độ Thử: hoá đơn phát hành lúc này đi vào môi trường thử của nhà cung cấp, không phải hoá đơn thật");
            return APIResponseWith<EInvoiceContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-5…8, 56; R-09-03-9 (AdjustmentOf). SelectAll ⇒ mọi bill đủ điều kiện ≤ 1000 (SELECT_OVER_LIMIT). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<EInvoiceBillDTO>>> SearchBills(EInvoiceBillSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            IReadOnlyCollection<int>? scope = null;
            var ignore = new List<int>();
            if (command.AdjustmentOf is { } originalId)
            {
                await Persistence.HotelScope.HotelScopeReferenceExtensions.RequireSameHotelAsync(_invoices, originalId, ct);
                scope = (await _invoiceBills.GetAllAsync(x => x.EInvoiceId == originalId, ct)).Select(x => x.ReservationId).Distinct().ToList();
            }
            if (command.EditingInvoiceId is { } editingId)
            {
                var editing = await _invoices.GetByIdAsync(editingId, cancellationToken: ct);
                if (editing is not null)
                {
                    ignore.Add(editing.Id);
                    if (editing.RelationType == (byte)EInvoiceRelationType.Replacement && editing.RelatedInvoiceId is { } related)
                        ignore.Add(related);
                }
            }
            var (bills, error) = await _bills.CandidatesAsync(command, scope, ignore, ct);
            if (error is not null)
                return APIResponseWith<List<EInvoiceBillDTO>>.WithMessage(false, error);
            if (command.AdjustmentOf is not null)
                bills = bills.Where(x => x.LockedByInvoiceId is null).ToList();
            var rows = bills.Select(EInvoiceBillReader.ToDto).ToList();
            if (command.SelectAll == true)
            {
                var eligible = rows.Where(x => x.IsEligible).ToList();
                eligible.ForEach(x => x.ServiceLines = []);   // chọn tất cả chỉ cần khoá bill, không cần dòng dịch vụ
                return eligible.Count > EInvoiceRules.MaxSelectAllBills
                    ? APIResponseWith<List<EInvoiceBillDTO>>.WithMessage(false, EInvoiceRules.MsgSelectOverLimit(eligible.Count))
                    : APIResponse<List<EInvoiceBillDTO>>.CreatePaged(eligible, eligible.Count, Math.Max(eligible.Count, 1), 1);
            }
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, EInvoiceRules.DefaultPageSize, EInvoiceRules.MaxPageSize);
            var ordered = command.OnlyUninvoiced == true
                ? rows.OrderBy(x => x.CompletedDate).ThenBy(x => x.ReservationId).ThenBy(x => x.FolioReservationRoomId.HasValue).ThenBy(x => x.FolioReservationRoomId).ThenBy(x => x.Page).ToList()
                : rows;
            var pageRows = ordered.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
            return APIResponse<List<EInvoiceBillDTO>>.CreatePaged(pageRows, ordered.Count, pageSize, pageIndex);
        }
        catch (Exception ex) when (ex is Domain.HotelScope.HotelAccessDeniedException or Domain.HotelScope.HotelReferenceNotFoundException)
        {
            return APIResponseWith<List<EInvoiceBillDTO>>.WithMessage(false, EInvoiceRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceBillDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-01-19 (đối tác Status true ≤ 20), R-09-01-22 (khách chưa ẩn danh hoá; khách gán phòng-đơn của các đơn đã chọn đứng trước), R-09-01-37 (cột cố định). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<EInvoiceBuyerOptionDTO>>> SearchBuyers(EInvoiceBuyerSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var keyword = command.Keyword?.Trim() ?? string.Empty;
            if (command.Kind == EInvoiceBuyerSourceType.Partner)
            {
                var partners = await _partners.SearchTopAsync(EInvoiceRules.MaxPartnerResults,
                    x => x.Status && (keyword == string.Empty || x.Name.Contains(keyword) || x.Code.Contains(keyword) || (x.TaxCode != null && x.TaxCode.Contains(keyword))),
                    q => q.OrderBy(x => x.Name), cancellationToken: ct);
                return APIResponseWith<List<EInvoiceBuyerOptionDTO>>.StatusOk(partners.Select(x => new EInvoiceBuyerOptionDTO
                {
                    Id = x.Id, Name = x.Name, TaxCode = x.TaxCode, Address = x.Address, Email = x.Email, IsDefault = x.IsDefault,
                }).ToList());
            }
            var reservationIds = EInvoiceBillReader.SplitList(command.ReservationIds).Select(x => int.TryParse(x, out var v) ? v : 0).Where(x => x > 0).Distinct().ToList();
            var assigned = new HashSet<int>();
            if (reservationIds.Count > 0)
            {
                var roomIds = await _reservationRooms.SearchAsync(x => reservationIds.Contains(x.ReservationId), select: x => x.Id, cancellationToken: ct);
                foreach (var chunk in roomIds.Chunk(EInvoiceRules.CustomerChunk))
                {
                    var ids = chunk.ToList();
                    assigned.UnionWith(await _roomCustomers.SearchAsync(x => ids.Contains(x.ReservationRoomId), select: x => x.CustomerId, cancellationToken: ct));
                }
            }
            var assignedIds = assigned.ToList();
            var customers = await _customers.SearchTopAsync(EInvoiceRules.MaxPartnerResults,
                x => !x.IsAnonymized && (keyword == string.Empty ? assignedIds.Contains(x.Id) : x.FullName.Contains(keyword)),
                q => q.OrderBy(x => x.FullName), cancellationToken: ct);
            return APIResponseWith<List<EInvoiceBuyerOptionDTO>>.StatusOk(customers
                .Select(x => new EInvoiceBuyerOptionDTO { Id = x.Id, Name = x.FullName, Address = x.Address, Email = x.Email, IsAssigned = assigned.Contains(x.Id) })
                .OrderByDescending(x => x.IsAssigned).ThenBy(x => x.Name).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceBuyerOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-03-19 (chuỗi quan hệ hai chiều), R-09-01-24 (số giấy tờ hiện đầy đủ — D90), R-09-02-15 (cảnh báo không trả mã CQT). Khách sạn khác ⇒ «Dữ liệu không tồn tại». [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<EInvoiceDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct);
            if (invoice is null)
                return APIResponseWith<EInvoiceDetailDTO>.WithMessage(false, EInvoiceRules.MsgNotFound);
            var items = (await _items.GetAllAsync(x => x.EInvoiceId == id, ct)).OrderBy(x => x.LineNo).ToList();
            var sources = await _itemSources.GetAllAsync(x => x.EInvoiceId == id, ct);
            var sourceIds = sources.ToLookup(x => x.EInvoiceItemId, x => x.TransactionId);
            var billRows = await _invoiceBills.GetAllAsync(x => x.EInvoiceId == id, ct);
            var facts = await _bills.LoadAsync(Keys(billRows), [id], ct);
            var locked = billRows.Where(x => x.IsLocked).Select(x => new EInvoiceBillKey(x.ReservationId, x.FolioReservationRoomId, x.Page)).ToHashSet();
            var summaries = await _taxSummaries.GetAllAsync(x => x.EInvoiceId == id, ct);
            var dto = new EInvoiceDetailDTO
            {
                Id = invoice.Id, DisplayNumber = EInvoiceRules.DisplayNumber(invoice.InvoiceNumber, invoice.Id), Status = invoice.Status, InvoiceType = (EInvoiceType)invoice.InvoiceType,
                HasTaxAuthorityCode = invoice.HasTaxAuthorityCode, InvoiceDate = invoice.InvoiceDate, LegalInvoiceDate = invoice.LegalInvoiceDate, TemplateNo = invoice.TemplateNo,
                SeriesSymbol = invoice.SeriesSymbol, ProviderCode = invoice.ProviderCode, ProviderEnvironment = invoice.ProviderEnvironment, SellerName = invoice.SellerName,
                SellerTaxCode = invoice.SellerTaxCode, SellerAddress = invoice.SellerAddress,
                Buyer = new EInvoiceBuyerDTO
                {
                    SourceType = (EInvoiceBuyerSourceType)invoice.BuyerSourceType, SourceId = invoice.BuyerSourceId, Name = invoice.BuyerName, TaxCode = invoice.BuyerTaxCode, Address = invoice.BuyerAddress,
                    IdCard = invoice.BuyerIdCard, IdType = invoice.BuyerIdType is { } t ? (EInvoiceBuyerIdType)t : null, BudgetUnitCode = invoice.BuyerBudgetUnitCode, Email = invoice.BuyerEmail,
                    Kind = invoice.BuyerKind is { } kind ? (EInvoiceBuyerKind)kind : null, NationalityId = invoice.BuyerNationalityId, Nationality = invoice.BuyerNationality,
                },
                RoomNightsGrouped = invoice.RoomNightsGrouped, LinesAdjusted = invoice.LinesAdjusted,
                BuyerPersonalDataCleared = invoice.BuyerPersonalDataCleared, NeedsRecheck = invoice.NeedsRecheck, PaymentMethod = (EPaymentMethodType)invoice.PaymentMethod, LinesMerged = invoice.LinesMerged,
                TotalAmountBeforeTax = invoice.TotalAmountBeforeTax, TotalTaxAmount = invoice.TotalTaxAmount, TotalAmount = invoice.TotalAmount, AmountInWords = invoice.AmountInWords,
                RelatedInvoiceId = invoice.RelatedInvoiceId, RelationType = invoice.RelationType is { } r ? (EInvoiceRelationType)r : null, RelationReason = invoice.RelationReason,
                RelationAgreementRef = invoice.RelationAgreementRef, RelationAgreementDate = invoice.RelationAgreementDate, SignedAt = invoice.SignedAt, InvoiceNumber = invoice.InvoiceNumber,
                LookupCode = invoice.LookupCode, TaxAuthorityCode = invoice.TaxAuthorityCode, ProviderInvoiceId = invoice.ProviderInvoiceId, IssueAttemptCount = invoice.IssueAttemptCount,
                IssueUnknownResult = invoice.IssueUnknownResult, IssuedAt = invoice.IssuedAt, CancelledAt = invoice.CancelledAt, CancelReason = invoice.CancelReason,
                CreatedDate = invoice.CreatedDate, CreatedUser = invoice.CreatedUser, Stamp = Stamp(invoice),
                Items = items.Select(x => new EInvoiceLineDTO
                {
                    LineNo = x.LineNo, Description = x.Description, ItemCode = x.ItemCode, Unit = x.Unit, Quantity = x.Quantity, UnitPrice = x.UnitPrice, AmountBeforeTax = x.AmountBeforeTax,
                    TaxRateType = x.TaxRateType, TaxAmount = x.TaxAmount, TransactionId = x.TransactionId, IsDiscountLine = x.IsDiscountLine, SourceCount = sourceIds[x.Id].Count(),
                    SourceTransactionIds = x.TransactionId is { } tx ? [tx] : sourceIds[x.Id].ToList(),
                }).ToList(),
                Bills = facts.Select(x => { var b = EInvoiceBillReader.ToDto(x); b.IsLocked = locked.Contains(x.Key); return b; }).ToList(),
                TaxSummaries = summaries.OrderBy(x => x.TaxRateType).Select(x => new EInvoiceTaxSummaryDTO { TaxRateType = x.TaxRateType, TotalAmountBeforeTax = x.TotalAmountBeforeTax, TotalTaxAmount = x.TotalTaxAmount }).ToList(),
            };
            if (invoice.LinesAdjusted && invoice.Status == EInvoiceStatus.Draft)
            {
                var txIds = dto.Items.SelectMany(x => x.SourceTransactionIds).Distinct().ToList();
                dto.SourceTotalAmount = txIds.Count == 0 ? 0m : (await _transactions.SearchAsync(x => txIds.Contains(x.Id), select: x => x.Total, cancellationToken: ct)).Sum();
            }
            dto.LastError = (await LastErrorsAsync([id], ct)).GetValueOrDefault(id);
            dto.Relations = await RelationChainAsync(invoice, ct);
            if (invoice.Status is EInvoiceStatus.Issued or EInvoiceStatus.Adjusted or EInvoiceStatus.Replaced && invoice.HasTaxAuthorityCode && string.IsNullOrEmpty(invoice.TaxAuthorityCode))
                dto.Warnings.Add(Issue(EInvoiceRules.CodeTaxAuthorityMissing, $"Nhà cung cấp {invoice.ProviderCode} không trả mã cơ quan thuế, hãy kiểm tra mã trên cổng nhà cung cấp", EInvoiceIssueLevel.Warn));
            return APIResponseWith<EInvoiceDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) when (ex is Domain.HotelScope.HotelAccessDeniedException or Domain.HotelScope.HotelReferenceNotFoundException)
        {
            return APIResponseWith<EInvoiceDetailDTO>.WithMessage(false, EInvoiceRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceDetailDTO>(ex); }
    }

    /// <summary>Ô lọc mã đặt phòng có chữ nhưng ngắn hơn <see cref="EInvoiceRules.MinReferenceFragment"/> ký tự (cùng luật ô tìm bill): đoạn quá ngắn khớp gần hết đơn, kéo cả bảng đơn vào bộ nhớ.</summary>
    private static bool ReferenceFilterTooShort(EInvoiceSearchPagedCommand command)
        => !string.IsNullOrWhiteSpace(command.BookingReference) && command.BookingReference.Trim().Length < EInvoiceRules.MinReferenceFragment;

    /// <summary>Bộ lọc danh sách theo nhóm (View) và các ô lọc; <paramref name="withStatus"/> false cho chip.</summary>
    private async Task<Expression<Func<EInvoice, bool>>> PredicateAsync(EInvoiceSearchPagedCommand command, bool withStatus, CancellationToken ct)
    {
        var view = command.View ?? EInvoiceListView.Draft;
        var allowed = ViewStatuses(view);
        var chosen = withStatus ? command.Status.Where(allowed.Contains).Distinct().ToList() : [];
        if (withStatus && chosen.Count == 0)
            chosen = allowed.ToList();   // trống = «Tất cả» của nhóm; M8 mở sẵn chip Đã phát hành ở FE (statusChips.default 2 — R-09-03-19)
        var statuses = withStatus ? chosen : allowed.ToList();
        var keyword = command.Keyword?.Trim();
        var number = command.InvoiceNumber?.Trim();
        List<int>? invoiceIds = null;
        if (!string.IsNullOrWhiteSpace(command.BookingReference))
        {
            var reference = command.BookingReference.Trim();
            var reservationIds = await _reservations.SearchAsync(x => x.BookingReference.Contains(reference), select: x => x.Id, cancellationToken: ct);
            invoiceIds = reservationIds.Count == 0 ? [] : (await _invoiceBills.SearchAsync(x => reservationIds.Contains(x.ReservationId), select: x => x.EInvoiceId, cancellationToken: ct)).Distinct().ToList();
        }
        var invoiceFrom = command.InvoiceDateFrom?.Date;
        var invoiceTo = command.InvoiceDateTo?.Date.AddDays(1);
        var legalFrom = command.LegalInvoiceDateFrom is { } lf ? DateOnly.FromDateTime(lf) : (DateOnly?)null;
        var legalTo = command.LegalInvoiceDateTo is { } lt ? DateOnly.FromDateTime(lt) : (DateOnly?)null;
        var createdFrom = command.CreatedDateFrom?.Date;
        var createdTo = command.CreatedDateTo?.Date.AddDays(1);
        return x => statuses.Contains(x.Status)
            && (string.IsNullOrEmpty(keyword) || x.BuyerName.Contains(keyword) || (x.BuyerTaxCode != null && x.BuyerTaxCode.Contains(keyword)))
            && (string.IsNullOrEmpty(number) || (x.InvoiceNumber != null && x.InvoiceNumber.Contains(number)))
            && (invoiceIds == null || invoiceIds.Contains(x.Id))
            && (invoiceFrom == null || x.InvoiceDate >= invoiceFrom) && (invoiceTo == null || x.InvoiceDate < invoiceTo)
            && (legalFrom == null || x.LegalInvoiceDate >= legalFrom) && (legalTo == null || x.LegalInvoiceDate <= legalTo)
            && (createdFrom == null || x.CreatedDate >= createdFrom) && (createdTo == null || x.CreatedDate < createdTo)
            && (command.NeedsRecheck == null || x.NeedsRecheck == command.NeedsRecheck)
            && (command.TotalAmountFrom == null || x.TotalAmount >= command.TotalAmountFrom) && (command.TotalAmountTo == null || x.TotalAmount <= command.TotalAmountTo);
    }

    /// <summary>Các trạng thái thuộc một màn xem danh sách.</summary>
    private static EInvoiceStatus[] ViewStatuses(EInvoiceListView view) => view switch
    {
        EInvoiceListView.Sign => [EInvoiceStatus.Draft, EInvoiceStatus.Signed],
        EInvoiceListView.Issued => [EInvoiceStatus.Issued, EInvoiceStatus.Adjusted, EInvoiceStatus.Replaced, EInvoiceStatus.Cancelled],
        EInvoiceListView.All => [EInvoiceStatus.Draft, EInvoiceStatus.Signed, EInvoiceStatus.Issued, EInvoiceStatus.Adjusted, EInvoiceStatus.Replaced, EInvoiceStatus.Cancelled],
        _ => [EInvoiceStatus.Draft],
    };

    /// <summary>Dòng danh sách: số đơn / bill / dòng, ngày hoàn tất lớn nhất + lập chậm, lỗi gần nhất, quan hệ, người tạo — mỗi loại MỘT lần đọc cho cả trang.</summary>
    private async Task<List<EInvoiceListItemDTO>> ToListItemsAsync(List<EInvoice> invoices, CancellationToken ct)
    {
        if (invoices.Count == 0)
            return [];
        var ids = invoices.Select(x => x.Id).ToList();
        var bills = await _invoiceBills.GetAllAsync(x => ids.Contains(x.EInvoiceId), ct);
        var lineCounts = (await _items.SearchAsync(x => ids.Contains(x.EInvoiceId), select: x => x.EInvoiceId, cancellationToken: ct)).GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());
        var reservationIds = bills.Select(x => x.ReservationId).Distinct().ToList();
        var completed = reservationIds.Count == 0 ? new Dictionary<int, DateOnly?>()
            : (await _reservationRooms.SearchAsync(x => reservationIds.Contains(x.ReservationId), select: x => new { x.ReservationId, x.StatusDateSystem }, cancellationToken: ct))
                .GroupBy(x => x.ReservationId).ToDictionary(x => x.Key, x => x.Max(r => r.StatusDateSystem));
        var references = reservationIds.Count == 0 ? new Dictionary<int, string>()
            : (await _reservations.SearchAsync(x => reservationIds.Contains(x.Id), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.BookingReference);
        var relatedIds = invoices.Where(x => x.RelatedInvoiceId is not null).Select(x => x.RelatedInvoiceId!.Value).Distinct().ToList();
        var related = relatedIds.Count == 0 ? new Dictionary<int, string?>()
            : (await _invoices.SearchAsync(x => relatedIds.Contains(x.Id), select: x => new { x.Id, x.InvoiceNumber }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.InvoiceNumber);
        var errors = await LastErrorsAsync(ids, ct);
        var settings = await SettingsAsync(ct);
        var day = await _timeSystem.GetAsync(ct);
        var list = invoices.Select(x =>
        {
            var own = bills.Where(b => b.EInvoiceId == x.Id).ToList();
            var done = own.Select(b => completed.GetValueOrDefault(b.ReservationId)).Where(d => d is not null).Select(d => d!.Value).DefaultIfEmpty().Max();
            var late = x.Status is EInvoiceStatus.Draft or EInvoiceStatus.Signed && settings.LateInvoiceWarnDays is { } n && day is not null && done != default
                && DateOnly.FromDateTime(day.Date).DayNumber - done.DayNumber > n;
            return new EInvoiceListItemDTO
            {
                Id = x.Id, DisplayNumber = EInvoiceRules.DisplayNumber(x.InvoiceNumber, x.Id), Status = x.Status, InvoiceType = (EInvoiceType)x.InvoiceType, BuyerName = x.BuyerName,
                BuyerTaxCode = x.BuyerTaxCode, OrderCount = own.Select(b => b.ReservationId).Distinct().Count(), BillCount = own.Count, LineCount = lineCounts.GetValueOrDefault(x.Id),
                TotalAmount = x.TotalAmount, InvoiceDate = x.InvoiceDate, LegalInvoiceDate = x.LegalInvoiceDate, InvoiceNumber = x.InvoiceNumber, SeriesSymbol = x.SeriesSymbol,
                LookupCode = x.LookupCode, RelatedInvoiceId = x.RelatedInvoiceId, RelationType = x.RelationType is { } r ? (EInvoiceRelationType)r : null,
                RelationText = x.RelationType is { } rt && x.RelatedInvoiceId is { } rid ? $"{((EInvoiceRelationType)rt).ToDisplayName()} {EInvoiceRules.DisplayNumber(related.GetValueOrDefault(rid), rid)}" : null,
                NeedsRecheck = x.NeedsRecheck, IssueAttemptCount = x.IssueAttemptCount, IssueUnknownResult = x.IssueUnknownResult, LastError = errors.GetValueOrDefault(x.Id),
                ProviderEnvironment = x.ProviderEnvironment, CompletedDate = done == default ? null : done, IsLate = late, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser,
                Stamp = Stamp(x), LinesAdjusted = x.LinesAdjusted,
                BookingReferences = own.Select(b => references.GetValueOrDefault(b.ReservationId)).Where(r => !string.IsNullOrEmpty(r)).Select(r => r!).Distinct().Order(StringComparer.Ordinal).ToList(),
            };
        }).ToList();
        await _userMapping.MapUserObjectsAsync<EInvoiceListItemDTO, MinApplicationUserDTO>(list);   // người tạo qua lõi (§9 — không tự tra bảng người dùng)
        foreach (var item in list)
            item.CreatedUserName = item.CreatedUser == 0 ? "Hệ thống" : item.CreatedUserObject?.DisplayName;
        return list;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] «Xuất dòng chọn» (R47.K, review vòng 1 mục 2): dòng do Mapster dựng từ EInvoice (thiếu cột tính) được dựng lại đầy đủ bằng <see cref="ToListItemsAsync"/>, giữ thứ tự. [Side-effect] Chỉ đọc.</remarks>
    public async Task EnrichExportRowsAsync(List<EInvoiceListItemDTO> rows, CancellationToken ct = default)
    {
        var missing = rows.Where(x => string.IsNullOrEmpty(x.DisplayNumber)).Select(x => x.Id).Distinct().ToList();
        if (missing.Count == 0)
            return;
        var invoices = await _invoices.GetAllAsync(x => missing.Contains(x.Id), ct);
        var full = (await ToListItemsAsync(invoices, ct)).ToDictionary(x => x.Id);
        for (var i = 0; i < rows.Count; i++)
        {
            if (string.IsNullOrEmpty(rows[i].DisplayNumber) && full.TryGetValue(rows[i].Id, out var item))
                rows[i] = item;
        }
    }

    /// <summary>Lỗi gần nhất của mỗi hoá đơn (EInvoiceProviderLog IsSuccess false mới nhất, rút gọn) — R-09-02-39.</summary>
    private async Task<Dictionary<int, string>> LastErrorsAsync(List<int> ids, CancellationToken ct)
    {
        // Review vòng 1 mục 9: KHÔNG trả ResponsePayload thô (có thể chứa khoá / token / số giấy tờ — D90 chỉ cho LƯU nguyên văn ở bảng); trả câu đã làm sạch: hành động + thời điểm.
        var logs = await _providerLogs.SearchAsync(x => ids.Contains(x.EInvoiceId) && !x.IsSuccess, select: x => new { x.Id, x.EInvoiceId, x.Action, x.CreatedDate }, cancellationToken: ct);
        return logs.GroupBy(x => x.EInvoiceId).ToDictionary(x => x.Key, x =>
        {
            var last = x.OrderByDescending(l => l.Id).First();
            return $"{last.Action.ToDisplayName()} không thành công lúc {last.CreatedDate:dd/MM/yyyy HH:mm}";
        });
    }

    /// <summary>Chuỗi quan hệ hai chiều (R-09-03-19): gốc + mọi hoá đơn có RelatedInvoiceId là gốc.</summary>
    private async Task<List<EInvoiceRelationDTO>> RelationChainAsync(EInvoice invoice, CancellationToken ct)
    {
        var rootId = invoice.RelatedInvoiceId ?? invoice.Id;
        var chain = await _invoices.GetAllAsync(x => x.Id == rootId || x.RelatedInvoiceId == rootId, ct);
        if (chain.Count <= 1)
            return [];
        return chain.OrderBy(x => x.Id == rootId ? 0 : 1).ThenBy(x => x.Id).Select(x => new EInvoiceRelationDTO
        {
            Id = x.Id, DisplayNumber = EInvoiceRules.DisplayNumber(x.InvoiceNumber, x.Id), IsOriginal = x.Id == rootId,
            RelationType = x.RelationType is { } r ? (EInvoiceRelationType)r : null,
            RelationTypeName = x.Id == rootId ? "Hoá đơn gốc" : x.RelationType is { } t ? ((EInvoiceRelationType)t).ToDisplayName() : string.Empty,
            Status = x.Status, SignedAt = x.SignedAt, RelationReason = x.RelationReason,
        }).ToList();
    }
}

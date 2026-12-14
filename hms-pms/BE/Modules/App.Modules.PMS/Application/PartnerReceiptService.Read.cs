using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

public partial class PartnerReceiptService
{
    private static readonly string[] _sortableFields = ["Code", "Name", "Debt", "Unallocated"];

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-11-5 / 42: sổ công nợ của MỌI đối tác tại ngày hệ thống (<see cref="PartnerDebtReader.LoadAllAsync"/>); chip <c>DebtState</c> chọn còn nợ (công nợ khác 0) / hết nợ / tất cả đối tác đã phát sinh công nợ,
    /// kể cả đối tác Ngừng sử dụng; đối tác chỉ lấy trong khách sạn (H1). Sắp (mặc định công nợ giảm dần rồi Id) → trang 50 / tối đa 100 (DC-14). [Side-effect] chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<List<PartnerDebtItemDTO>>> SearchPagedAsync(PartnerDebtSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, PartnerReceiptRules.DefaultPageSize, PartnerReceiptRules.MaxPageSize);
            if (await SystemDateAsync(ct) is not { } today)
                return APIResponseWith<List<PartnerDebtItemDTO>>.WithMessage(false, FolioRules.MsgNoSystemDate);

            var rows = SortRows(await DebtRowsAsync(command, today, ct), command);
            var page = rows.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
            return APIResponse<List<PartnerDebtItemDTO>>.CreatePaged(page, rows.Count, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerDebtItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Cùng tập dòng với danh sách, BỎ chip <c>DebtState</c> để mỗi chip tự đếm nhóm của nó. [Side-effect] chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EPartnerDebtState>>>> Count(PartnerDebtSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            if (await SystemDateAsync(ct) is not { } today)
                return APIResponseWith<List<StatusCountDTO<EPartnerDebtState>>>.WithMessage(false, FolioRules.MsgNoSystemDate);

            var counts = (await DebtRowsAsync(command, today, ct)).GroupBy(StateOf).ToDictionary(g => g.Key, g => g.Count());
            return APIResponseWith<List<StatusCountDTO<EPartnerDebtState>>>.StatusOk(StatusCountBuilder.Build(counts, [EPartnerDebtState.Owing, EPartnerDebtState.Settled]));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EPartnerDebtState>>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đúng bộ lọc + thứ tự của danh sách, mọi trang; KHÔNG xuất theo dòng chọn (màn không chọn dòng). [Side-effect] một dòng nhật ký «Kết xuất dữ liệu» của lõi.</remarks>
    public async Task<APIResponse<ExportFileDto>> Export(ExportRequest<PartnerDebtSearchPagedCommand> request, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.SelectedIds is { Count: > 0 })
                return APIResponseWith<ExportFileDto>.WithMessage(false, PartnerReceiptRules.MsgExportByFilterOnly);
            if (await SystemDateAsync(ct) is not { } today)
                return APIResponseWith<ExportFileDto>.WithMessage(false, FolioRules.MsgNoSystemDate);

            var command = request.Search ?? new PartnerDebtSearchPagedCommand();
            var rows = SortRows(await DebtRowsAsync(command, today, ct), command);
            return await _export.ExportRowsAsync(rows, PartnerReceiptRules.LogObject, "export", ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ExportFileDto>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Khoản công nợ của MỘT đối tác, cũ nhất trước; OnlyOutstanding trống = true như bảng ở hộp. [Side-effect] một dòng nhật ký «Kết xuất dữ liệu» của lõi.</remarks>
    public async Task<APIResponse<ExportFileDto>> ExportReceivables(ExportRequest<PartnerReceivableSearchPagedCommand> request, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.SelectedIds is { Count: > 0 } || request.Search is not { } command)
                return APIResponseWith<ExportFileDto>.WithMessage(false, PartnerReceiptRules.MsgExportByFilterOnly);
            var partner = await _partners.GetByIdAsync(command.PartnerId, cancellationToken: ct);
            if (partner is null)
                return APIResponseWith<ExportFileDto>.WithMessage(false, FolioRules.MsgNotFound);

            var ledger = await _debts.LoadAsync(partner.Id, await SystemDateAsync(ct) ?? AppClock.Now.Date, ct);
            var rows = ledger.Lines.Where(x => command.OnlyOutstanding == false || x.Outstanding > 0).Select(x => ToExportRow(partner, x)).ToList();
            return await _export.ExportRowsAsync(rows, $"{PartnerReceiptRules.LogObject}/Receivables", "export", ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ExportFileDto>(ex); }
    }

    /// <summary>
    /// Mọi đối tác đã phát sinh công nợ, khớp Mã / Tên / Trạng thái và «Bộ lọc nâng cao» (đi qua <see cref="SearchBuilder"/> trên bảng Đối tác, hoa / thường theo collation CSDL),
    /// CHƯA lọc chip công nợ — dùng chung cho danh sách, số đếm chip và tệp Excel.
    /// </summary>
    private async Task<List<PartnerDebtItemDTO>> DebtRowsAsync(PartnerDebtSearchPagedCommand command, DateTime today, CancellationToken ct)
    {
        var ledgers = await _debts.LoadAllAsync(today, ct);
        var ids = ledgers.Select(x => x.PartnerId).ToList();
        command.Code = FolioRules.Clean(command.Code);
        command.Name = FolioRules.Clean(command.Name);
        var predicate = SearchBuilder.BuildPredicate<Partner, PartnerDebtSearchPagedCommand>(command, x => ids.Contains(x.Id));
        var partners = (await _partners.GetAllAsync(predicate, ct)).ToDictionary(x => x.Id);
        return ledgers.Where(x => partners.ContainsKey(x.PartnerId))
            .Select(x => ToItem(new PartnerDebtItemDTO(), partners[x.PartnerId], x))
            .ToList();
    }

    /// <summary>Lọc chip công nợ rồi sắp theo cột đang chọn (mặc định công nợ giảm dần), khoá phụ Id.</summary>
    private static List<PartnerDebtItemDTO> SortRows(List<PartnerDebtItemDTO> all, PartnerDebtSearchPagedCommand command)
    {
        var rows = command.DebtState is { } state ? all.Where(x => StateOf(x) == state) : all;
        var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
        var ascending = ListStandard.IsAscending(command.SortType);
        IOrderedEnumerable<PartnerDebtItemDTO> sorted = sortBy switch
        {
            "Code" => ascending ? rows.OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase) : rows.OrderByDescending(x => x.Code, StringComparer.OrdinalIgnoreCase),
            "Name" => ascending ? rows.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase) : rows.OrderByDescending(x => x.Name, StringComparer.OrdinalIgnoreCase),
            "Unallocated" => ascending ? rows.OrderBy(x => x.Unallocated) : rows.OrderByDescending(x => x.Unallocated),
            "Debt" when ascending => rows.OrderBy(x => x.Debt),
            _ => rows.OrderByDescending(x => x.Debt),
        };
        return sorted.ThenBy(x => x.Id).ToList();
    }

    /// <summary>Công nợ khác 0 (kể cả âm) = còn nợ.</summary>
    private static EPartnerDebtState StateOf(PartnerDebtItemDTO row) => row.Debt != 0 ? EPartnerDebtState.Owing : EPartnerDebtState.Settled;

    /// <summary>Gán tường minh từng trường của một dòng Excel khoản công nợ.</summary>
    private static PartnerReceivableExportRowDTO ToExportRow(Partner partner, PartnerDebtLine x) => new()
    {
        PartnerCode = partner.Code, PartnerName = partner.Name,
        TransactionId = x.TransactionId, ReservationId = x.ReservationId, BookingReference = x.BookingReference, DateSystem = x.DateSystem, AgeDays = x.AgeDays,
        Amount = x.Amount, ReversedAmount = x.ReversedAmount, AllocatedAmount = x.AllocatedAmount, Outstanding = x.Outstanding,
    };

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-11-4 / 10…14 / 41: <c>GetByIdAsync</c> (khách sạn khác ⇒ 403); CanReceive = không mặc định và công nợ &gt; 0. [Side-effect] chỉ đọc.</remarks>
    public async Task<APIResponse<PartnerDebtSummaryDTO>> GetPartnerDebt(int partnerId, CancellationToken ct = default)
    {
        try
        {
            var partner = await _partners.GetByIdAsync(partnerId, cancellationToken: ct);
            if (partner is null)
                return APIResponseWith<PartnerDebtSummaryDTO>.WithMessage(false, FolioRules.MsgNotFound);
            var today = await SystemDateAsync(ct);
            var ledger = await _debts.LoadAsync(partnerId, today ?? AppClock.Now.Date, ct);
            var dto = ToItem(new PartnerDebtSummaryDTO(), partner, ledger);
            dto.SystemDate = today;
            dto.CanReceive = today is not null && !partner.IsDefault && ledger.Debt > 0;
            return APIResponseWith<PartnerDebtSummaryDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDebtSummaryDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-11-11 / 14, UI-08-11-5: dòng gốc (không dòng đối ứng, không trang 100), cũ nhất trước; OnlyOutstanding trống = true. [Side-effect] chỉ đọc.</remarks>
    public async Task<APIResponse<List<PartnerReceivableLineDTO>>> SearchReceivablesAsync(PartnerReceivableSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, PartnerReceiptRules.DefaultPageSize, PartnerReceiptRules.MaxPageSize);
            if (await _partners.GetByIdAsync(command.PartnerId, cancellationToken: ct) is null)
                return APIResponseWith<List<PartnerReceivableLineDTO>>.WithMessage(false, FolioRules.MsgNotFound);
            var ledger = await _debts.LoadAsync(command.PartnerId, await SystemDateAsync(ct) ?? AppClock.Now.Date, ct);
            var lines = ledger.Lines.Where(x => command.OnlyOutstanding == false || x.Outstanding > 0).ToList();
            var page = lines.Skip((pageIndex - 1) * pageSize).Take(pageSize).Select(ToLineDto).ToList();
            return APIResponse<List<PartnerReceivableLineDTO>>.CreatePaged(page, lines.Count, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerReceivableLineDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] UI-08-11-6, R-08-11-2: phiếu Kind 0 và Kind 1 mới nhất trước; IsReversed = có phiếu đảo trỏ về. [Side-effect] chỉ đọc.</remarks>
    public async Task<APIResponse<List<PartnerReceiptItemDTO>>> SearchReceiptsAsync(PartnerReceiptSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, PartnerReceiptRules.DefaultPageSize, PartnerReceiptRules.MaxPageSize);
            if (await _partners.GetByIdAsync(command.PartnerId, cancellationToken: ct) is null)
                return APIResponseWith<List<PartnerReceiptItemDTO>>.WithMessage(false, FolioRules.MsgNotFound);
            var partnerId = command.PartnerId;
            var data = await _receipts.SearchPagedAsync(pageIndex, pageSize, x => x.PartnerId == partnerId, q => q.OrderByDescending(x => x.DateSystem).ThenByDescending(x => x.Id), cancellationToken: ct);
            if (!data.Status)
                return APIResponseWith<List<PartnerReceiptItemDTO>>.WithMessage(false, data.Message);
            var rows = await ToItemsAsync<PartnerReceiptItemDTO>(data.Data ?? [], ct);
            return APIResponse<List<PartnerReceiptItemDTO>>.CreatePaged(rows, data.Total, data.PageSize > 0 ? data.PageSize : pageSize, data.PageIndex > 0 ? data.PageIndex : pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerReceiptItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] M6, R-08-11-37: phiếu đảo không có dòng phân bổ; dư chưa phân bổ của phiếu = Số tiền − tổng phân bổ (phiếu thu). [Side-effect] chỉ đọc.</remarks>
    public async Task<APIResponse<PartnerReceiptDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var receipt = await _receipts.GetByIdAsync(id, cancellationToken: ct);
            if (receipt is null)
                return APIResponseWith<PartnerReceiptDetailDTO>.WithMessage(false, FolioRules.MsgNotFound);
            var dto = (await ToItemsAsync<PartnerReceiptDetailDTO>([receipt], ct))[0];
            var partner = await _partners.FirstOrDefaultAsync(x => x.Id == receipt.PartnerId, cancellationToken: ct);
            dto.PartnerId = receipt.PartnerId;
            dto.PartnerCode = partner?.Code ?? string.Empty;
            dto.PartnerName = partner?.Name ?? string.Empty;
            if (dto.ReversedById is { } reversalId)
                dto.ReversedByDate = (await _receipts.FirstOrDefaultAsync(x => x.Id == reversalId, cancellationToken: ct))?.DateSystem;

            if (receipt.Kind == PartnerReceiptRules.KindReceipt)
            {
                var allocations = await _allocations.GetAllAsync(x => x.PartnerReceiptId == id, ct);
                // R88-OK: tối đa 200 dòng phân bổ mỗi phiếu (R-08-11-27, chặn lúc ghi) ⇒ chỉ tra ĐÚNG các giao dịch đó, không nạp mọi Receivable của đối tác
                var rows = allocations.Count == 0 ? new Dictionary<int, FolioReceivableRow>() : (await _receivables.GetByIdsAsync(allocations.Select(x => x.TransactionId).ToList(), ct)).ToDictionary(x => x.Id);
                dto.Allocations = allocations.OrderBy(x => x.Id).Select(x =>
                {
                    rows.TryGetValue(x.TransactionId, out var row);
                    return new PartnerReceiptAllocationLineDTO { TransactionId = x.TransactionId, ReservationId = row?.ReservationId ?? 0, BookingReference = row?.BookingReference ?? string.Empty, DateSystem = row?.DateSystem, Amount = x.Amount };
                }).ToList();
                dto.Unallocated = receipt.Amount - dto.AllocatedAmount;
            }
            return APIResponseWith<PartnerReceiptDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerReceiptDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-11-15 / 16 / 23 / 27: dịch vụ Payment (Nature 1, PaymentKind 0), không IsCash, đang dùng; Receivable còn nợ &gt; 0 cũ nhất trước, trần 500 (decisions #20). [Side-effect] chỉ đọc.</remarks>
    public async Task<APIResponse<PartnerReceiptCreateContextDTO>> GetCreateContext(int partnerId, CancellationToken ct = default)
    {
        try
        {
            var partner = await _partners.GetByIdAsync(partnerId, cancellationToken: ct);
            if (partner is null)
                return APIResponseWith<PartnerReceiptCreateContextDTO>.WithMessage(false, FolioRules.MsgNotFound);
            var today = await SystemDateAsync(ct);
            var ledger = await _debts.LoadAsync(partnerId, today ?? AppClock.Now.Date, ct);
            var open = ledger.Lines.Where(x => x.Outstanding > 0).ToList();
            var dto = new PartnerReceiptCreateContextDTO
            {
                PartnerId = partner.Id, PartnerCode = partner.Code, PartnerName = partner.Name, PartnerStatus = partner.Status, IsDefault = partner.IsDefault,
                Debt = ledger.Debt, Unallocated = ledger.Unallocated, SystemDate = today, Services = await PaymentServicesAsync(ct),
                Receivables = open.Take(PartnerReceiptRules.MaxCreateReceivables).Select(ToLineDto).ToList(), ReceivableTotal = open.Count,
            };
            return APIResponseWith<PartnerReceiptCreateContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerReceiptCreateContextDTO>(ex); }
    }

    /// <summary>Dịch vụ chọn được cho phiếu thu (R-08-11-15): Payment, PaymentKind Payment, không tiền mặt, đang Sử dụng, cùng khách sạn (H1).</summary>
    private async Task<List<PartnerReceiptServiceOptionDTO>> PaymentServicesAsync(CancellationToken ct)
    {
        var typeIds = (await _serviceTypes.GetAllAsync(x => x.Nature == EServiceTypeNature.Payment && x.PaymentKind == EServiceTypePaymentKind.Payment, ct)).Select(x => x.Id).ToList();
        if (typeIds.Count == 0)
            return [];
        var services = await _services.GetAllAsync(x => typeIds.Contains(x.ServiceTypeId) && x.Status && !x.IsCash, ct);
        return services.OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
            .Select(x => new PartnerReceiptServiceOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, RequirePaymentRef = x.RequirePaymentRef }).ToList();
    }

    /// <summary>Gán tường minh từng trường của dòng M1 / M2.</summary>
    private static T ToItem<T>(T dto, Partner partner, PartnerDebtLedger ledger) where T : PartnerDebtItemDTO
    {
        dto.Id = partner.Id;
        dto.Code = partner.Code;
        dto.Name = partner.Name;
        dto.Status = partner.Status;
        dto.IsDefault = partner.IsDefault;
        dto.Debt = ledger.Debt;
        dto.Unallocated = ledger.Unallocated;
        dto.Age0To30 = ledger.Age0To30;
        dto.Age31To60 = ledger.Age31To60;
        dto.Age61To90 = ledger.Age61To90;
        dto.AgeOver90 = ledger.AgeOver90;
        return dto;
    }

    /// <summary>Đổi phiếu sang DTO: tên dịch vụ, phiếu đảo trỏ về, tổng / số dòng phân bổ, người ghi (lõi).</summary>
    private async Task<List<T>> ToItemsAsync<T>(IReadOnlyList<PartnerReceipt> receipts, CancellationToken ct) where T : PartnerReceiptItemDTO, new()
    {
        if (receipts.Count == 0)
            return [];
        var ids = receipts.Select(x => x.Id).ToList();
        var serviceIds = receipts.Select(x => x.ServiceId).Distinct().ToList();
        var services = (await _services.GetAllAsync(x => serviceIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var reversals = (await _receipts.GetAllAsync(x => x.ReversesReceiptId != null && ids.Contains(x.ReversesReceiptId.Value), ct)).ToDictionary(x => x.ReversesReceiptId!.Value, x => x.Id);
        var allocations = (await _allocations.GetAllAsync(x => ids.Contains(x.PartnerReceiptId), ct)).GroupBy(x => x.PartnerReceiptId).ToDictionary(g => g.Key, g => (Sum: g.Sum(x => x.Amount), Count: g.Count()));
        var rows = receipts.Select(x =>
        {
            allocations.TryGetValue(x.Id, out var allocated);
            var reversedBy = reversals.TryGetValue(x.Id, out var reversalId) ? reversalId : (int?)null;
            return new T
            {
                Id = x.Id, Kind = x.Kind, ServiceId = x.ServiceId, ServiceName = services.GetValueOrDefault(x.ServiceId) ?? string.Empty, PaymentRef = x.PaymentRef, Amount = x.Amount,
                DateSystem = x.DateSystem, Note = x.Note, ReversesReceiptId = x.ReversesReceiptId, IsReversed = reversedBy is not null, ReversedById = reversedBy,
                AllocatedAmount = allocated.Sum, AllocationCount = allocated.Count, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser,
            };
        }).ToList();
        await _userMapping.MapUserObjectsAsync<T, MinApplicationUserDTO>(rows);
        ct.ThrowIfCancellationRequested();
        return rows;
    }
}

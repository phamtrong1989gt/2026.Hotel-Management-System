using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC của <see cref="StockCountService"/> — M1, M4 (danh sách + chip), M3 / M5 (đầu phiếu + lưới dòng), ngữ cảnh, ô chọn sản phẩm. Chỉ đọc, không khoá, không nhật ký.</summary>
public partial class StockCountService
{
    private static readonly string[] _sortableFields = ["Id", "CountDate", "Status", "CreatedDate", "SubmittedDate", "ResolvedDate"];

    private static readonly EStockCountStatus[] _listChips = [EStockCountStatus.Draft, EStockCountStatus.PendingApproval, EStockCountStatus.Posted, EStockCountStatus.Rejected];

    private static readonly EStockCountStatus[] _reviewChips = [EStockCountStatus.PendingApproval, EStockCountStatus.Posted, EStockCountStatus.Rejected];

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-44: lọc VÀ, sắp mặc định CreatedDate giảm dần rồi Id; 50 / tối đa 100; đếm mù (DiffLineCount null cho phiếu Nháp). [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<StockCountDTO>>> SearchPagedAsync(StockCountSearchPagedCommand command, CancellationToken ct = default) => SearchCoreAsync(command, review: false, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-06-31, 32: CHỈ phiếu đã gửi duyệt (SubmittedUser có giá trị); sắp mặc định SubmittedDate tăng dần rồi Id. [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<StockCountDTO>>> SearchReview(StockCountSearchPagedCommand command, CancellationToken ct = default) => SearchCoreAsync(command, review: true, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<StatusCountDTO<EStockCountStatus>>>> Count(StockCountSearchPagedCommand command, CancellationToken ct = default) => CountCoreAsync(command, review: false, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<StatusCountDTO<EStockCountStatus>>>> CountReview(StockCountSearchPagedCommand command, CancellationToken ct = default) => CountCoreAsync(command, review: true, ct);

    private async Task<APIResponse<List<StockCountDTO>>> SearchCoreAsync(StockCountSearchPagedCommand command, bool review, CancellationToken ct)
    {
        try
        {
            var error = await ValidateFilterAsync(command, ct);
            if (error is not null)
                return APIResponseWith<List<StockCountDTO>>.WithMessage(false, error.Value.Message, error.Value.Field);

            var (page, size) = Paging(command.PageIndex, command.PageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            Func<IQueryable<StockCount>, IOrderedQueryable<StockCount>> order = string.IsNullOrEmpty(sortBy)
                ? (review ? q => q.OrderBy(x => x.SubmittedDate).ThenBy(x => x.Id) : q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id))
                : q => q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id);
            var result = await _counts.SearchPagedAsync(page, size, Predicate(command, withStatus: true, review), order, cancellationToken: ct);
            var items = await ToDtosAsync(result.Data ?? [], ct);
            return APIResponse<List<StockCountDTO>>.CreatePaged(items, result.Total, result.PageSize > 0 ? result.PageSize : size, result.PageIndex > 0 ? result.PageIndex : page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockCountDTO>>(ex); }
    }

    private async Task<APIResponse<List<StatusCountDTO<EStockCountStatus>>>> CountCoreAsync(StockCountSearchPagedCommand command, bool review, CancellationToken ct)
    {
        try
        {
            var error = await ValidateFilterAsync(command, ct);
            if (error is not null)
                return APIResponseWith<List<StatusCountDTO<EStockCountStatus>>>.WithMessage(false, error.Value.Message, error.Value.Field);

            var chips = review ? _reviewChips : _listChips;
            var counts = new Dictionary<EStockCountStatus, int>();
            foreach (var status in chips)
            {
                var basePredicate = Predicate(command, withStatus: false, review);
                var value = status;
                counts[status] = await _counts.CountAsync(And(basePredicate, x => x.Status == value), ct);
            }

            return APIResponseWith<List<StatusCountDTO<EStockCountStatus>>>.StatusOk(StatusCountBuilder.Build(counts, chips));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EStockCountStatus>>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đầu phiếu + đếm dòng; CanResolve / ResolveBlockedMessage theo NGƯỜI XEM (R-12-06-4, 6, 8, 9). Khách sạn khác ⇒ «Dữ liệu không tồn tại» (không lộ). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<StockCountDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var count = await _counts.GetByIdAsync(id, cancellationToken: ct);
            if (count is null)
                return APIResponseWith<StockCountDetailDTO>.WithMessage(false, ResponseMessages.NotFound);

            // A-131: đếm bằng truy vấn (GROUP BY / COUNT), không đọc từng dòng.
            var stat = (await _lines.StatsByCountAsync([id], ct)).FirstOrDefault() ?? new StockCountLineStat(id, 0, 0);
            var day = await SystemDateAsync(ct);
            var dto = new StockCountDetailDTO();
            var warehouse = await _warehouses.FirstOrDefaultAsync(x => x.Id == count.WarehouseId, cancellationToken: ct);
            Fill(dto, count, warehouse, stat, day);
            const EStockCountLineResult notPosted = EStockCountLineResult.NotPosted, changed = EStockCountLineResult.StockChanged;
            dto.PendingLineCount = await _lines.CountAsync(x => x.StockCountId == id && (x.Result == notPosted || x.Result == changed), ct);
            dto.MissingCountLineCount = await _lines.CountAsync(x => x.StockCountId == id && (x.Result == notPosted || x.Result == changed) && x.CountedQuantity == null, ct);
            dto.StockChangedLineCount = await _lines.CountAsync(x => x.StockCountId == id && x.Result == changed, ct);
            dto.DoneLineCount = stat.LineCount - dto.PendingLineCount;
            dto.SystemDate = day;
            dto.CurrentThreshold = await ThresholdAsync(ct);
            if (count.Status != EStockCountStatus.Draft)
            {
                // R-12-06-36: đếm bằng ĐÚNG điều kiện của bộ lọc SearchLines (phiếu Nháp để null — đếm mù).
                var flags = await ViewFlagsAsync(count, count.ThresholdAtSubmit, await CurrentStockAsync(count, day, ct), ct);
                dto.ViewDiffLineCount = flags.Count(x => x.HasDifference);
                dto.OverThresholdLineCount = flags.Count(x => x.OverThreshold);
            }

            var me = _currentUser.UserId;
            if (count.Status == EStockCountStatus.PendingApproval)
            {
                var isOwner = me == count.CreatedUser || me == count.SubmittedUser;
                dto.CanResolve = !isOwner;
                dto.ResolveBlockedMessage = isOwner
                    ? StockCountRules.MsgSecondPersonGuide
                    : dto.IsOverdue ? StockCountRules.OverdueGuideMessage(count.CountDate) : null;
            }

            await _userMapping.MapUserObjectAsync<StockCountDetailDTO, MinApplicationUserDTO>(dto);
            return APIResponseWith<StockCountDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<StockCountDetailDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R88: phân trang ở máy chủ, Id tăng dần; ĐẾM MÙ (DEV CHỐT 1): phiếu Nháp + dòng cần ghi chưa từng ghi (StockAtPosting trống) ⇒ không trả tồn / lệch / vượt ngưỡng.
    /// Phiếu Chờ duyệt: tồn hiện tại tại ngày hệ thống bằng MỘT câu GROUP BY cho cả kho (R-12-06-10). [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<List<StockCountLineDTO>>> SearchLines(StockCountLineSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.StockCountId is not > 0)
                return APIResponseWith<List<StockCountLineDTO>>.WithMessage(false, ResponseMessages.NotFound, nameof(command.StockCountId));
            if (command.Result.Any(x => !Enum.IsDefined(x)))
                return APIResponseWith<List<StockCountLineDTO>>.WithMessage(false, StockTransferRules.MsgFilterInvalid, nameof(command.Result));

            var count = await _counts.GetByIdAsync(command.StockCountId.Value, cancellationToken: ct);
            if (count is null)
                return APIResponseWith<List<StockCountLineDTO>>.WithMessage(false, ResponseMessages.NotFound);

            var countId = count.Id;
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var keyed = key.Length > 0;
            var productIds = keyed
                ? await _products.SearchAsync(x => x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key), null, x => x.Id, ct)   // chiếu Id (A-131)
                : [];
            var results = command.Result.Distinct().ToList();
            var anyResult = results.Count > 0;
            var threshold = count.Status == EStockCountStatus.Draft ? await ThresholdAsync(ct) : count.ThresholdAtSubmit;
            var current = await CurrentStockAsync(count, count.Status == EStockCountStatus.PendingApproval ? await SystemDateAsync(ct) : null, ct);

            // Có lệch / Vượt ngưỡng tính ra từ DTO (không lưu) ⇒ lọc Id ở máy chủ rồi mới phân trang (R-12-06-36).
            var byFlag = command.HasDifference || command.OverThreshold;
            List<int> flaggedIds = byFlag
                ? (await ViewFlagsAsync(count, threshold, current, ct))
                    .Where(x => (!command.HasDifference || x.HasDifference) && (!command.OverThreshold || x.OverThreshold))
                    .Select(x => x.Id).ToList()
                : [];
            var notCounted = command.NotCounted;
            const EStockCountLineResult notPosted = EStockCountLineResult.NotPosted, changed = EStockCountLineResult.StockChanged;

            var (page, size) = Paging(command.PageIndex, command.PageSize);
            var paged = await _lines.SearchPagedAsync(
                page, size,
                x => x.StockCountId == countId && (!keyed || productIds.Contains(x.ProductId)) && (!anyResult || results.Contains(x.Result))
                    && (!byFlag || flaggedIds.Contains(x.Id))
                    && (!notCounted || ((x.Result == notPosted || x.Result == changed) && x.CountedQuantity == null)),
                q => q.OrderBy(x => x.Id),
                cancellationToken: ct);
            var rows = paged.Data ?? [];

            var ids = rows.Select(x => x.ProductId).Distinct().ToList();
            var products = ids.Count == 0 ? [] : (await _products.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var units = await UnitNamesAsync(products.Values, ct);

            var items = rows.Select(line => ToLineDto(count, line, products.GetValueOrDefault(line.ProductId), units, threshold, current)).ToList();
            return APIResponse<List<StockCountLineDTO>>.CreatePaged(items, paged.Total, paged.PageSize > 0 ? paged.PageSize : size, paged.PageIndex > 0 ? paged.PageIndex : page);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<List<StockCountLineDTO>>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockCountLineDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Ngày hệ thống qua VW-01 (trống khi chưa có — R-12-04-9); mọi kho kể cả đã ngừng, sắp theo Mã; CF-21 hiện tại. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<StockCountFormContextDTO>> GetFormContext(CancellationToken ct = default)
    {
        try
        {
            var warehouses = await _warehouses.GetAllAsync(ct);
            var threshold = await ThresholdAsync(ct);
            var dto = new StockCountFormContextDTO
            {
                SystemDate = await SystemDateAsync(ct),
                Warehouses = warehouses
                    .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                    .Select(x => new StockWarehouseOptionDTO
                    {
                        Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive,
                        IsMain = string.Equals(x.Code, Warehouse.MainWarehouseCode, StringComparison.OrdinalIgnoreCase),
                    })
                    .ToList(),
                Threshold = threshold,
                UseThreshold = threshold is not null,
                UserId = _currentUser.UserId,
            };
            return APIResponseWith<StockCountFormContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountFormContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-10: UseWarehouse true, MỌI Status; bỏ sản phẩm đã có dòng của phiếu (R-12-04-11); tối đa 20 mục sắp theo Mã. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StockProductOptionDTO>>> SearchProducts(StockCountProductLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            List<int> existing = [];
            if (command.StockCountId is > 0)
            {
                var countId = command.StockCountId.Value;
                existing = (await _lines.GetAllAsync(x => x.StockCountId == countId, ct)).Select(x => x.ProductId).ToList();
            }

            var products = await _products.SearchTopAsync(
                StockCountRules.MaxLookupItems,
                x => x.UseWarehouse && !existing.Contains(x.Id) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            var units = await UnitNamesAsync(products, ct);
            var options = products.Select(x => new StockProductOptionDTO
            {
                Id = x.Id, Code = x.Code, Name = x.Name, UnitName = units.GetValueOrDefault(x.UnitId) ?? string.Empty,
                DisplayName = $"{x.Code} · {x.Name}{StockTransferRules.ProductStateSuffix(x.Status, x.UseWarehouse)}",
            }).ToList();
            return APIResponseWith<List<StockProductOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<List<StockProductOptionDTO>>.StatusOk([]);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockProductOptionDTO>>(ex); }
    }

    /// <summary>Kiểm bộ lọc danh sách (R-12-04-44 + Ngoại lệ RANGE_INVALID): Từ ≤ Đến; Id &gt; 0; trạng thái đã khai; kho &gt; 0, ≤ 100, MỌI kho thuộc khách sạn (kho khách sạn khác không thấy ⇒ «Bộ lọc không hợp lệ.»).</summary>
    private async Task<(string Message, string Field)?> ValidateFilterAsync(StockCountSearchPagedCommand command, CancellationToken ct)
    {
        if (command.DateFrom is { } from && command.DateTo is { } to && from > to)
            return (StockTransferRules.MsgRangeInvalid, nameof(command.DateFrom));
        if (command.Id is <= 0)
            return (StockTransferRules.MsgFilterInvalid, nameof(command.Id));
        if (command.Status.Any(x => !Enum.IsDefined(x)))
            return (StockTransferRules.MsgFilterInvalid, nameof(command.Status));
        var warehouseIds = command.WarehouseId.Distinct().ToList();
        if (warehouseIds.Count == 0)
            return null;
        if (warehouseIds.Any(x => x <= 0) || warehouseIds.Count > StockCountRules.MaxWarehouseFilter
            || await _warehouses.CountAsync(x => warehouseIds.Contains(x.Id), ct) != warehouseIds.Count)
            return (StockTransferRules.MsgFilterInvalid, nameof(command.WarehouseId));
        return null;
    }

    /// <summary>Điều kiện lọc phiếu (đã có phạm vi khách sạn ở repository). <paramref name="withStatus"/> false cho hàng chip; <paramref name="review"/> ⇒ chỉ phiếu đã gửi duyệt.</summary>
    private static Expression<Func<StockCount, bool>> Predicate(StockCountSearchPagedCommand command, bool withStatus, bool review)
    {
        var id = command.Id;
        var statuses = withStatus ? command.Status.Distinct().ToList() : [];
        var anyStatus = statuses.Count > 0;
        var warehouses = command.WarehouseId.Distinct().ToList();
        var anyWarehouse = warehouses.Count > 0;
        DateTime? from = command.DateFrom?.ToDateTime(TimeOnly.MinValue);
        DateTime? before = command.DateTo?.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return x => (id == null || x.Id == id)
                    && (!anyStatus || statuses.Contains(x.Status))
                    && (!anyWarehouse || warehouses.Contains(x.WarehouseId))
                    && (from == null || x.CountDate >= from)
                    && (before == null || x.CountDate < before)
                    && (!review || x.SubmittedUser != null);
    }

    /// <summary>Ghép hai điều kiện bằng VÀ (thay tham số của vế phải bằng tham số của vế trái).</summary>
    private static Expression<Func<StockCount, bool>> And(Expression<Func<StockCount, bool>> left, Expression<Func<StockCount, bool>> right)
    {
        var body = new ParameterSwap(right.Parameters[0], left.Parameters[0]).Visit(right.Body)!;
        return Expression.Lambda<Func<StockCount, bool>>(Expression.AndAlso(left.Body, body), left.Parameters[0]);
    }

    /// <summary>Tồn hiện tại theo sản phẩm tại ngày hệ thống — chỉ phiếu Chờ duyệt đã có ngày (R-12-06-10); còn lại null.</summary>
    private async Task<Dictionary<int, decimal>?> CurrentStockAsync(StockCount count, DateTime? day, CancellationToken ct)
        => count.Status == EStockCountStatus.PendingApproval && day is { } d ? await WarehouseStockAsync(count.WarehouseId, d, ct) : null;

    /// <summary>
    /// Hàm làm gì: cờ «Có lệch» / «Vượt ngưỡng» của MỌI dòng một phiếu (≤ 1000 — R-12-04-12), lấy từ chính <see cref="ToLineDto"/> nên bộ lọc, số đếm và cột màn xem luôn khớp;
    /// dòng đang ẩn tồn (đếm mù) không có lệch / cờ nên không bao giờ khớp (R-12-06-36). Tham số: phiếu, ngưỡng áp dụng, tồn hiện tại. Trả về: cờ theo Id dòng. Tác dụng phụ: không.
    /// </summary>
    private async Task<List<(int Id, bool HasDifference, bool OverThreshold)>> ViewFlagsAsync(StockCount count, decimal? threshold, Dictionary<int, decimal>? current, CancellationToken ct)
    {
        var countId = count.Id;
        var lines = await _lines.SearchAsync(x => x.StockCountId == countId, cancellationToken: ct);
        var noUnits = new Dictionary<int, string>();
        return lines.Select(line =>
        {
            var dto = ToLineDto(count, line, null, noUnits, threshold, current);
            // Cột lệch của màn xem theo trạng thái: Đã ghi = Lệch đã ghi; Chờ duyệt = theo tồn hiện tại; còn lại = theo tồn lúc bắt đầu đếm.
            var shown = count.Status switch
            {
                EStockCountStatus.Posted => dto.Difference,
                EStockCountStatus.PendingApproval => dto.CurrentDifference,
                _ => dto.ExpectedDifference,
            };
            return (line.Id, shown is { } d && d != 0, dto.OverThreshold == true);
        }).ToList();
    }

    /// <summary>Đổi một tham số của cây biểu thức sang tham số khác.</summary>
    private sealed class ParameterSwap(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        /// <inheritdoc />
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }

    /// <summary>Trang phiếu → DTO: tên kho (một truy vấn), số dòng / số dòng lệch (một truy vấn chiếu cột), ngày hệ thống (Quá ngày), tên người.</summary>
    private async Task<List<StockCountDTO>> ToDtosAsync(List<StockCount> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
            return [];
        var countIds = rows.Select(x => x.Id).ToList();
        var byCount = (await _lines.StatsByCountAsync(countIds, ct)).ToDictionary(x => x.StockCountId);   // MỘT câu GROUP BY (A-131)
        var warehouseIds = rows.Select(x => x.WarehouseId).Distinct().ToList();
        var warehouses = (await _warehouses.GetAllAsync(x => warehouseIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var day = await SystemDateAsync(ct);

        var items = rows.Select(row =>
        {
            var dto = new StockCountDTO();
            Fill(dto, row, warehouses.GetValueOrDefault(row.WarehouseId), byCount.GetValueOrDefault(row.Id) ?? new StockCountLineStat(row.Id, 0, 0), day);
            return dto;
        }).ToList();
        await _userMapping.MapUserObjectsAsync<StockCountDTO, MinApplicationUserDTO>(items);
        return items;
    }

    private static void Fill(StockCountDTO dto, StockCount row, Warehouse? warehouse, StockCountLineStat lines, DateTime? day)
    {
        dto.Id = row.Id;
        dto.CountDate = row.CountDate;
        dto.WarehouseId = row.WarehouseId;
        dto.WarehouseName = warehouse?.Name ?? string.Empty;
        dto.WarehouseActive = warehouse?.IsActive ?? false;
        dto.Status = row.Status;
        dto.Reason = row.Reason;
        dto.LineCount = lines.LineCount;
        // ĐẾM MÙ (DEV CHỐT 1): phiếu Nháp không lộ số dòng lệch (suy ra tồn sổ).
        dto.DiffLineCount = row.Status == EStockCountStatus.Draft ? null : lines.DiffLineCount;
        dto.IsOverdue = day is { } d && row.CountDate.Date < d;
        dto.ThresholdAtSubmit = row.ThresholdAtSubmit;
        dto.CreatedDate = row.CreatedDate;
        dto.CreatedUser = row.CreatedUser;
        dto.SubmittedUser = row.SubmittedUser;
        dto.SubmittedDate = row.SubmittedDate;
        dto.ResolvedUser = row.ResolvedUser;
        dto.ResolvedDate = row.ResolvedDate;
        dto.ResolveNote = row.ResolveNote;
        dto.UpdatedDate = row.UpdatedDate;
        dto.UpdatedUser = row.UpdatedUser;
    }

    /// <summary>
    /// Hàm làm gì: một dòng → DTO với giá trị tính ra (R-12-04-16, R-12-06-10). ĐẾM MÙ: phiếu Nháp + dòng cần ghi chưa từng ghi ⇒ ẩn tồn / lệch / vượt ngưỡng.
    /// Tham số: phiếu, dòng, sản phẩm, tên đơn vị, ngưỡng áp dụng, tồn hiện tại theo sản phẩm (chỉ phiếu Chờ duyệt). Trả về: DTO. Tác dụng phụ: không.
    /// </summary>
    private static StockCountLineDTO ToLineDto(StockCount count, StockCountLine line, Product? product, Dictionary<int, string> units, decimal? threshold, Dictionary<int, decimal>? current)
    {
        // A-139 (3): ẩn theo KẾT QUẢ — phiếu Nháp, dòng Chưa ghi ⇒ không trả tồn sổ (dòng Tồn đã đổi lộ tồn lúc ghi cho M5 Xác nhận tồn mới).
        var hidden = count.Status == EStockCountStatus.Draft && line.Result == EStockCountLineResult.NotPosted;
        var dto = new StockCountLineDTO
        {
            Id = line.Id, StockCountId = line.StockCountId, ProductId = line.ProductId,
            ProductCode = product?.Code ?? string.Empty, ProductName = product?.Name ?? string.Empty,
            UnitName = product is null ? string.Empty : units.GetValueOrDefault(product.UnitId) ?? string.Empty,
            CountedQuantity = line.CountedQuantity, UnitPrice = line.UnitPrice, Result = line.Result,
            StockAtPosting = line.StockAtPosting, Difference = line.Difference, StockMovementId = line.StockMovementId,
            ResultMessage = line.ResultMessage, Note = line.Note, StockHidden = hidden, UpdatedDate = line.UpdatedDate,
        };
        if (hidden)
            return dto;

        dto.ExpectedStock = line.ExpectedStock;
        if (line.CountedQuantity is { } counted)
        {
            var difference = counted - line.ExpectedStock;
            dto.ExpectedDifference = difference;
            dto.DifferenceValue = StockCountRules.DifferenceValue(difference, line.UnitPrice);
            dto.OverThreshold = StockCountRules.OverThreshold(difference, line.UnitPrice, threshold);
        }

        // R-12-04-16: phiếu Đã ghi hiện «Lệch đã ghi» ⇒ giá trị tính theo đúng số đó; dòng không ghi gì (Bỏ qua) để trống.
        if (count.Status == EStockCountStatus.Posted)
            dto.DifferenceValue = line.Difference is { } recorded ? StockCountRules.DifferenceValue(recorded, line.UnitPrice) : null;

        if (current is not null && StockCountRules.NeedsPosting(line.Result))
        {
            var stock = current.GetValueOrDefault(line.ProductId);
            dto.CurrentStock = stock;
            dto.StockDiffers = stock != line.ExpectedStock;
            if (line.CountedQuantity is { } c)
            {
                dto.CurrentDifference = c - stock;
                dto.CurrentDifferenceValue = StockCountRules.DifferenceValue(c - stock, line.UnitPrice);
            }
        }

        return dto;
    }
}

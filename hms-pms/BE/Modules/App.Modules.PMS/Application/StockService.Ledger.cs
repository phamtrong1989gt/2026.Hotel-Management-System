using System.Globalization;
using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần SỔ BIẾN ĐỘNG + ô chọn + ngữ cảnh của <see cref="StockService"/> (F-12-02; ô chọn / dải tồn của F-12-03). Chỉ đọc (R-12-02-1, 22).
/// </summary>
public partial class StockService
{
    private static readonly string[] _ledgerSortable = ["Id", "Date", "Type", "Quantity", "CreatedDate"];

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Từ ngày &gt; Đến ngày ⇒ «Từ ngày không được lớn hơn Đến ngày.» (field DateFrom, không đọc — R-12-02-12); sản phẩm / kho khách sạn khác, Id ≤ 0, Loại / Nguồn / nhóm Nghiệp vụ ngoài giá trị, người ghi âm ⇒ «Bộ lọc không hợp lệ.» (R-12-02-3).
    /// Sắp mặc định <c>Date</c> giảm dần rồi <c>Id</c> giảm dần (R-12-02-13). [Side-effect] Một đọc trang + sản phẩm + kho + người dùng + dòng chi tiết (dòng tự sinh) + dòng kiểm kê (dòng Điều chỉnh).
    /// </remarks>
    public async Task<APIResponse<List<StockMovementDTO>>> SearchPagedAsync(StockMovementSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var invalid = await ValidateLedgerAsync<List<StockMovementDTO>>(command, ct);
            if (invalid is not null)
                return invalid;

            var predicate = LedgerFilter(command, ParseTypes(command.Type), ParseGroups(command.OperationGroup));
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _ledgerSortable);
            var ascending = ListStandard.IsAscending(command.SortType);
            var (page, size) = Paging(command.PageIndex, command.PageSize);
            var data = await _movements.SearchPagedAsync(
                page, size, predicate,
                q => string.IsNullOrEmpty(sortBy)
                    ? q.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                    : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var rows = (data.Data ?? []).Select(ToMovementDto<StockMovementDTO>).ToList();
            await HydrateMovementsAsync(rows, ct);
            return APIResponse<List<StockMovementDTO>>.CreatePaged(rows, data.Total, size, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockMovementDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Cùng bộ lọc trừ nhóm Nghiệp vụ; MỘT câu GROUP BY theo nơi ghi rồi cộng vào bốn nhóm (R-12-02-27); «Tất cả» = mọi dòng khớp. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EStockOperationGroup>>>> Count(StockMovementSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var invalid = await ValidateLedgerAsync<List<StatusCountDTO<EStockOperationGroup>>>(command, ct);
            if (invalid is not null)
                return invalid;
            var origins = await _movements.CountByOriginAsync(LedgerFilter(command, ParseTypes(command.Type), null), ct);
            var counts = new Dictionary<EStockOperationGroup, int>();
            foreach (var ((isAuto, isTransfer, type), count) in origins)
            {
                if (StockRules.OperationGroupOf(isAuto, isTransfer, type) is { } group)
                    counts[group] = counts.GetValueOrDefault(group) + count;
            }

            var chips = StatusCountBuilder.BuildAllValues(counts);
            chips[0].Count = origins.Values.Sum();   // «Tất cả» khớp danh sách kể cả dòng không thuộc nhóm nào
            return APIResponseWith<List<StatusCountDTO<EStockOperationGroup>>>.StatusOk(chips);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EStockOperationGroup>>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Nạp theo điều kiện trên repository có phạm vi ⇒ dòng khách sạn khác không thấy ⇒ «Dữ liệu không tồn tại». [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<StockMovementDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _movements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (entity == null)
                return APIResponseWith<StockMovementDetailDTO>.WithMessage(false, ResponseMessages.NotFound);
            var dto = ToMovementDto<StockMovementDetailDTO>(entity);
            var product = await _products.FirstOrDefaultAsync(x => x.Id == entity.ProductId, cancellationToken: ct);
            if (product != null)
                dto.UnitName = await UnitNameAsync(product.UnitId, ct);
            await HydrateMovementsAsync([dto], ct);
            return APIResponseWith<StockMovementDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockMovementDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ sản phẩm <c>UseWarehouse</c> và <c>Status</c> true (R-12-03-3); tìm chứa Mã / Tên; tối đa 20 mục sắp theo Mã. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StockProductOptionDTO>>> SearchProducts(StockProductLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var products = await _products.SearchTopAsync(
                StockRules.MaxLookupItems,
                x => x.Status && x.UseWarehouse && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<StockProductOptionDTO>>.StatusOk(await ToProductOptionsAsync(products, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockProductOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Danh sách NẠP SẴN của ô lọc: mọi sản phẩm của khách sạn kể cả đã tắt theo dõi / ngừng (R-12-02-10; nhãn như ô lọc Chuyển kho) và các người ghi đã có dòng sổ (0 = «Hệ thống»). [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<StockTransferFilterOptionsDTO>> GetFilterOptions(CancellationToken ct = default)
    {
        try
        {
            var products = await _products.SearchAsync(select: StockTransferRules.ProductFilterColumns, cancellationToken: ct);
            var creators = (await _movements.GetCreatorIdsAsync(ct)).Select(x => new StockMovementDTO { CreatedUser = x }).ToList();
            var named = creators.Where(x => x.CreatedUser > 0).ToList();
            if (named.Count > 0)
                await _userMapping.MapUserObjectsAsync<StockMovementDTO, MinApplicationUserDTO>(named);

            return APIResponseWith<StockTransferFilterOptionsDTO>.StatusOk(new StockTransferFilterOptionsDTO
            {
                Products = StockTransferRules.ProductFilterOptions(products),
                Creators = creators
                    .Select(x => new StockTransferFilterOptionDTO
                    {
                        Id = x.CreatedUser,
                        Name = x.CreatedUser == 0 ? StockRules.SystemUserName
                            : string.IsNullOrWhiteSpace(x.CreatedUserObject?.DisplayName) ? x.CreatedUser.ToString(CultureInfo.InvariantCulture) : x.CreatedUserObject.DisplayName,
                    })
                    .ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockTransferFilterOptionsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Ngày hệ thống qua VW-01 (trống khi chưa có); mọi kho kể cả đã ngừng, sắp theo Mã. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<StockFormContextDTO>> GetFormContext(CancellationToken ct = default)
    {
        try
        {
            var warehouses = await _warehouses.GetAllAsync(ct);
            var options = warehouses
                .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .Select(x => new StockWarehouseOptionDTO
                {
                    Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive,
                    IsMain = string.Equals(x.Code, Warehouse.MainWarehouseCode, StringComparison.OrdinalIgnoreCase),
                })
                .ToList();
            return APIResponseWith<StockFormContextDTO>.StatusOk(new StockFormContextDTO { SystemDate = await SystemDateAsync(ct), Warehouses = options });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockFormContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Tồn tại ngày hệ thống, không khoá (lúc ghi tính lại dưới khoá); kho không thuộc khách sạn ⇒ tồn trống. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<StockReceiveStockDTO>> GetStock(StockReceiveStockQuery query, CancellationToken ct = default)
    {
        try
        {
            if (query.ProductId is not { } productId)
                return APIResponseWith<StockReceiveStockDTO>.WithMessage(false, StockTransferRules.MsgProductRequired, nameof(StockReceiveStockQuery.ProductId));
            var product = await _products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken: ct);
            if (product == null)
                return APIResponseWith<StockReceiveStockDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(StockReceiveStockQuery.ProductId));

            var systemDate = await SystemDateAsync(ct);
            var result = new StockReceiveStockDTO
            {
                SystemDate = systemDate, UnitName = await UnitNameAsync(product.UnitId, ct),
                HasAnyMovement = await _movements.AnyAsync(x => x.ProductId == product.Id, ct),
            };
            if (systemDate is { } day && query.WarehouseId is { } warehouseId && await _warehouses.AnyAsync(x => x.Id == warehouseId, ct))
                result.Stock = (await _movements.GetStockByWarehouseAsync(product.Id, [warehouseId], day, ct)).GetValueOrDefault(warehouseId);
            return APIResponseWith<StockReceiveStockDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiveStockDTO>(ex); }
    }

    /// <summary>Kiểm bộ lọc sổ (R-12-02-3, 11, 12); null = hợp lệ.</summary>
    private async Task<APIResponse<TResult>?> ValidateLedgerAsync<TResult>(StockMovementSearchPagedCommand command, CancellationToken ct)
    {
        if (command.DateFrom is { } from && command.DateTo is { } to && from > to)
            return APIResponseWith<TResult>.WithMessage(false, StockTransferRules.MsgRangeInvalid, nameof(StockMovementSearchPagedCommand.DateFrom));
        if (ParseTypes(command.Type) is null || command.Source is not (null or StockRules.SourceManual or StockRules.SourceAuto)
            || ParseGroups(command.OperationGroup) is null || command.CreatedUser < 0
            || !await ProductValidAsync(command.ProductId, ct) || !await WarehousesValidAsync(command.WarehouseId, ct))
            return APIResponseWith<TResult>.WithMessage(false, StockTransferRules.MsgFilterInvalid);
        return null;
    }

    /// <summary>Biểu thức lọc sổ (mọi biến bắt null = không lọc phía đó — R-12-02-11; nhóm Nghiệp vụ cùng thứ tự ưu tiên với <see cref="StockRules.OperationGroupOf"/>).</summary>
    private static Expression<Func<StockMovement, bool>> LedgerFilter(StockMovementSearchPagedCommand command, List<EStockMovementType>? types, List<EStockOperationGroup>? groups)
    {
        var createdUser = command.CreatedUser;
        var anyGroup = groups is { Count: > 0 };
        var receive = anyGroup && groups!.Contains(EStockOperationGroup.Receive);
        var sale = anyGroup && groups!.Contains(EStockOperationGroup.Sale);
        var transfer = anyGroup && groups!.Contains(EStockOperationGroup.Transfer);
        var counted = anyGroup && groups!.Contains(EStockOperationGroup.Count);
        var productId = command.ProductId;
        var warehouses = command.WarehouseId is { Count: > 0 } w ? w.Distinct().ToList() : null;
        var typeList = types is { Count: > 0 } ? types : null;
        var auto = command.Source switch { StockRules.SourceAuto => (bool?)true, StockRules.SourceManual => false, _ => null };
        DateTime? from = command.DateFrom?.ToDateTime(TimeOnly.MinValue);
        DateTime? to = command.DateTo?.ToDateTime(TimeOnly.MinValue);
        return x => (productId == null || x.ProductId == productId)
            && (warehouses == null || warehouses.Contains(x.WarehouseId))
            && (typeList == null || typeList.Contains(x.Type))
            && (auto == null || (auto == true ? x.ReferenceTransactionItemId != null : x.ReferenceTransactionItemId == null))
            && (createdUser == null || x.CreatedUser == createdUser)
            && (!anyGroup
                || (sale && x.ReferenceTransactionItemId != null)
                || (transfer && x.ReferenceTransactionItemId == null && x.TransferId != null)
                || (counted && x.ReferenceTransactionItemId == null && x.TransferId == null && x.Type == EStockMovementType.Adjustment)
                || (receive && x.ReferenceTransactionItemId == null && x.TransferId == null && x.Type == EStockMovementType.Import))
            && (from == null || x.Date >= from)
            && (to == null || x.Date <= to);
    }

    /// <summary>Danh sách số → nhóm Nghiệp vụ; ngoài 0–3 ⇒ null (bộ lọc sai); rỗng ⇒ rỗng.</summary>
    private static List<EStockOperationGroup>? ParseGroups(List<int>? values)
    {
        if (values is not { Count: > 0 })
            return [];
        if (values.Any(x => x is < 0 or > 255 || !Enum.IsDefined(typeof(EStockOperationGroup), (byte)x)))
            return null;
        return values.Select(x => (EStockOperationGroup)(byte)x).Distinct().ToList();
    }

    /// <summary>Danh sách số → Loại; ngoài 0–2 ⇒ null (bộ lọc sai); rỗng ⇒ rỗng.</summary>
    private static List<EStockMovementType>? ParseTypes(List<int>? values)
    {
        if (values is not { Count: > 0 })
            return [];
        if (values.Any(x => x is < 0 or > 255 || !Enum.IsDefined(typeof(EStockMovementType), (byte)x)))
            return null;
        return values.Select(x => (EStockMovementType)(byte)x).Distinct().ToList();
    }

    /// <summary>Mục ô chọn «Mã · Tên» (kèm tình trạng) + đơn vị tính (một truy vấn đơn vị).</summary>
    private async Task<List<StockProductOptionDTO>> ToProductOptionsAsync(List<Product> products, CancellationToken ct)
    {
        var units = await UnitNamesAsync(products, ct);
        return products
            .Select(x => new StockProductOptionDTO
            {
                Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} · {x.Name}{StockTransferRules.ProductStateSuffix(x.Status, x.UseWarehouse)}",
                UnitName = units.GetValueOrDefault(x.UnitId, string.Empty),
            })
            .ToList();
    }
}

using System.Globalization;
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
/// Phần ĐỌC của <see cref="StockTransferService"/>: SearchPaged · GetById · GetMovements · SearchProducts · GetFilterOptions · GetFormContext · GetStock. Chỉ dữ liệu của khách sạn đang làm việc (repository có phạm vi); KHÔNG ghi gì.
/// </summary>
public partial class StockTransferService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Từ ngày &gt; Đến ngày ⇒ chặn, không đọc (R-12-07-25); Id lọc ≤ 0 ⇒ «Bộ lọc không hợp lệ.». Sắp mặc định <c>Date</c> giảm dần rồi <c>Id</c> giảm dần; cột sắp lạ ⇒ về mặc định; mặc định 50 dòng, tối đa 100 (R-12-07-26).
    /// [Side-effect] Đọc trang phiếu + MỘT truy vấn sản phẩm + MỘT truy vấn kho + tên người dùng.
    /// </remarks>
    public async Task<APIResponse<List<StockTransferDTO>>> SearchPagedAsync(StockTransferSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.Id is <= 0 || command.CreatedUser is <= 0 || command.ProductId is <= 0
                || command.FromWarehouseId?.Any(x => x <= 0) == true || command.ToWarehouseId?.Any(x => x <= 0) == true)
                return APIResponseWith<List<StockTransferDTO>>.WithMessage(false, StockTransferRules.MsgFilterInvalid);
            if (command.DateFrom is { } from && command.DateTo is { } to && from > to)
                return APIResponseWith<List<StockTransferDTO>>.WithMessage(false, StockTransferRules.MsgRangeInvalid, nameof(StockTransferSearchPagedCommand.DateFrom));

            var predicate = SearchBuilder.BuildPredicate<StockTransfer, StockTransferSearchPagedCommand>(command);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => string.IsNullOrEmpty(sortBy)
                    ? q.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                    : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<StockTransfer, StockTransferDTO>(data);
            await HydrateAsync(result.Data, ct);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockTransferDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Nạp theo điều kiện trên repository có phạm vi nên phiếu khách sạn khác không thấy ⇒ «Dữ liệu không tồn tại» (F-12-07 NOT_FOUND). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<StockTransferDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (entity == null)
                return APIResponseWith<StockTransferDetailDTO>.WithMessage(false, ResponseMessages.NotFound);

            var dto = new StockTransferDetailDTO
            {
                Id = entity.Id, Date = entity.Date, ProductId = entity.ProductId, FromWarehouseId = entity.FromWarehouseId, ToWarehouseId = entity.ToWarehouseId,
                Quantity = entity.Quantity, Note = entity.Note, CreatedDate = entity.CreatedDate, CreatedUser = entity.CreatedUser,
            };
            var product = await _products.FirstOrDefaultAsync(x => x.Id == entity.ProductId, cancellationToken: ct);
            if (product != null)
                dto.UnitName = await UnitNameAsync(product.UnitId, ct);

            await HydrateAsync([dto], ct);
            return APIResponseWith<StockTransferDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockTransferDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Kiểm phiếu trên repository có phạm vi TRƯỚC (phiếu khách sạn khác ⇒ «Dữ liệu không tồn tại»); dòng sắp theo Id = thứ tự ghi (R-12-07-14). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<StockTransferMovementDTO>>> GetMovements(int id, CancellationToken ct = default)
    {
        try
        {
            if (!await _repository.AnyAsync(x => x.Id == id, ct))
                return APIResponseWith<List<StockTransferMovementDTO>>.WithMessage(false, ResponseMessages.NotFound);

            var movements = await _movements.GetAllAsync(x => x.TransferId == id, ct);
            var warehouseIds = movements.Select(x => x.WarehouseId).Distinct().ToList();
            var warehouses = (await _warehouses.GetAllAsync(x => warehouseIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var items = movements.OrderBy(x => x.Id).Select(x => ToMovementDto(x, warehouses)).ToList();
            return APIResponseWith<List<StockTransferMovementDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockTransferMovementDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Ô chọn của hộp «Chuyển kho»: chỉ sản phẩm <c>UseWarehouse</c> và <c>Status</c> true (R-12-07-4); tìm chứa theo Mã / Tên, tối đa 20 mục sắp theo Mã. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<StockTransferProductOptionDTO>>> SearchProducts(StockTransferProductLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = LookupKey(command);
            var products = await _products.SearchTopAsync(
                MaxLookupItems,
                x => x.Status && x.UseWarehouse && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<StockTransferProductOptionDTO>>.StatusOk(await ToProductOptionsAsync(products, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockTransferProductOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Danh sách NẠP SẴN của hai ô lọc chọn (R-12-07-25 không hạn chế bộ lọc): MỌI sản phẩm của khách sạn đang làm việc — kể cả đã ngừng / thôi theo dõi kho — chữ là tên kèm «(đã ngừng)» / «(không theo dõi kho)» [AI-PROPOSED],
    /// thêm mã CHỈ khi trùng tên; người tạo = tài khoản đã tạo ít nhất một phiếu của khách sạn (repository có phạm vi), chữ là tên hiển thị (trùng tên thì FE thêm số, như ô lọc người của Ca). [Side-effect] Đọc sản phẩm, cột người tạo của phiếu, tên người dùng; không ghi.
    /// </remarks>
    public async Task<APIResponse<StockTransferFilterOptionsDTO>> GetFilterOptions(CancellationToken ct = default)
    {
        try
        {
            var products = await _products.SearchAsync(select: StockTransferRules.ProductFilterColumns, cancellationToken: ct);
            var creatorIds = (await _repository.SearchAsync<int>(select: x => x.CreatedUser, cancellationToken: ct)).Distinct().Order().ToList();
            var creators = creatorIds.Select(x => new StockTransferDTO { CreatedUser = x }).ToList();
            if (creators.Count > 0)
                await _userMapping.MapUserObjectsAsync<StockTransferDTO, MinApplicationUserDTO>(creators);

            return APIResponseWith<StockTransferFilterOptionsDTO>.StatusOk(new StockTransferFilterOptionsDTO
            {
                Products = StockTransferRules.ProductFilterOptions(products),
                Creators = creators
                    .Select(x => new StockTransferFilterOptionDTO
                    {
                        Id = x.CreatedUser,
                        Name = string.IsNullOrWhiteSpace(x.CreatedUserObject?.DisplayName) ? x.CreatedUser.ToString(CultureInfo.InvariantCulture) : x.CreatedUserObject.DisplayName,
                    })
                    .ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockTransferFilterOptionsDTO>(ex); }
    }

    /// <summary>Chữ tìm sản phẩm đã bỏ khoảng trắng đầu cuối, chữ thường.</summary>
    private static string LookupKey(StockTransferProductLookupCommand command) => (command.Key ?? string.Empty).Trim().ToLower();

    /// <summary>Dựng mục ô chọn «Mã · Tên» + tên đơn vị tính, một truy vấn đơn vị cho cả danh sách.</summary>
    private async Task<List<StockTransferProductOptionDTO>> ToProductOptionsAsync(List<Product> products, CancellationToken ct)
    {
        var unitIds = products.Select(x => x.UnitId).Distinct().ToList();
        var units = unitIds.Count == 0 ? [] : await _units.GetAllAsync(x => unitIds.Contains(x.Id), ct);
        var unitNames = units.ToDictionary(x => x.Id, x => x.Name);
        return products
            .Select(x => new StockTransferProductOptionDTO
            {
                Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} · {x.Name}",
                UnitName = unitNames.GetValueOrDefault(x.UnitId, string.Empty),
            })
            .ToList();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Ngày hệ thống qua VW-01; danh sách gồm cả kho đã Ngừng sử dụng, sắp theo Mã. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<StockTransferFormContextDTO>> GetFormContext(CancellationToken ct = default)
    {
        try
        {
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            var warehouses = await _warehouses.GetAllAsync(ct);
            var options = warehouses
                .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .Select(x => new StockTransferWarehouseOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive, IsMain = IsMainWarehouse(x) })
                .ToList();
            return APIResponseWith<StockTransferFormContextDTO>.StatusOk(new StockTransferFormContextDTO { SystemDate = systemDate, Warehouses = options });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockTransferFormContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Tồn tại ngày hệ thống, không khoá (số chỉ để xem — lúc ghi tính lại dưới khoá và so <c>ExpectedStock</c>); kho không thuộc khách sạn ⇒ ô đó trống. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<StockTransferStockDTO>> GetStock(StockTransferStockQuery query, CancellationToken ct = default)
    {
        try
        {
            if (query.ProductId is not { } productId)
                return APIResponseWith<StockTransferStockDTO>.WithMessage(false, StockTransferRules.MsgProductRequired, nameof(StockTransferStockQuery.ProductId));
            var product = await _products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken: ct);
            if (product == null)
                return APIResponseWith<StockTransferStockDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(StockTransferStockQuery.ProductId));

            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            var result = new StockTransferStockDTO { SystemDate = systemDate, UnitName = await UnitNameAsync(product.UnitId, ct) };
            if (systemDate is { } day)
            {
                var requested = new[] { query.FromWarehouseId, query.ToWarehouseId }.OfType<int>().Distinct().ToList();
                var known = requested.Count == 0 ? [] : (await _warehouses.GetAllAsync(x => requested.Contains(x.Id), ct)).Select(x => x.Id).ToList();
                var stock = await _movements.GetStockByWarehouseAsync(product.Id, known, day, ct);
                result.FromStock = StockOf(query.FromWarehouseId, known, stock);
                result.ToStock = StockOf(query.ToWarehouseId, known, stock);
            }

            return APIResponseWith<StockTransferStockDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockTransferStockDTO>(ex); }
    }

    /// <summary>Tồn của một kho trong lượt đọc: kho chưa chọn hoặc không thuộc danh sách ⇒ null; chưa có sổ ⇒ 0.</summary>
    private static decimal? StockOf(int? warehouseId, List<int> known, Dictionary<int, decimal> stock)
        => warehouseId is { } id && known.Contains(id) ? stock.GetValueOrDefault(id) : null;

    /// <summary>Kho chính của khách sạn (so mã, không phân biệt hoa thường).</summary>
    private static bool IsMainWarehouse(Warehouse warehouse) => string.Equals(warehouse.Code, Warehouse.MainWarehouseCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Một dòng sổ kho của phiếu chuyển kèm tên, trạng thái kho và mức tăng giảm tồn.</summary>
    private static StockTransferMovementDTO ToMovementDto(StockMovement movement, Dictionary<int, Warehouse> warehouses)
    {
        var warehouse = warehouses.GetValueOrDefault(movement.WarehouseId);
        return new StockTransferMovementDTO
        {
            Id = movement.Id,
            Type = movement.Type,
            WarehouseId = movement.WarehouseId,
            WarehouseName = warehouse?.Name ?? string.Empty,
            WarehouseActive = warehouse?.IsActive ?? true,
            Quantity = movement.Quantity,
            StockChange = StockTransferRules.StockChange(movement.Type, movement.Quantity),
        };
    }

    /// <summary>
    /// Hàm làm gì: gắn mã / tên sản phẩm, tên + cờ Sử dụng của hai kho (R-12-07-27: kho đã ngừng vẫn hiện tên) và người tạo cho các dòng. Tham số: các DTO; token huỷ.
    /// Trả về: không. Tác dụng phụ: MỘT truy vấn sản phẩm, MỘT truy vấn kho, đọc tên người dùng; sửa DTO tại chỗ.
    /// </summary>
    private async Task HydrateAsync<TDto>(List<TDto>? rows, CancellationToken ct) where TDto : StockTransferDTO
    {
        if (rows is not { Count: > 0 })
            return;

        var productIds = rows.Select(x => x.ProductId).Distinct().ToList();
        var warehouseIds = rows.SelectMany(x => new[] { x.FromWarehouseId, x.ToWarehouseId }).Distinct().ToList();
        var products = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var warehouses = (await _warehouses.GetAllAsync(x => warehouseIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);

        foreach (var row in rows)
        {
            if (products.TryGetValue(row.ProductId, out var product))
            {
                row.ProductCode = product.Code;
                row.ProductName = product.Name;
            }

            if (warehouses.TryGetValue(row.FromWarehouseId, out var source))
            {
                row.FromWarehouseName = source.Name;
                row.FromWarehouseActive = source.IsActive;
            }

            if (warehouses.TryGetValue(row.ToWarehouseId, out var target))
            {
                row.ToWarehouseName = target.Name;
                row.ToWarehouseActive = target.IsActive;
            }
        }

        await _userMapping.MapUserObjectsAsync<TDto, MinApplicationUserDTO>(rows);
    }
}

using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần TỒN KHO của <see cref="StockService"/> (F-12-01 — M1 + chip Tình trạng). Tồn TÍNH RA bằng MỘT câu GROUP BY (VW-13, R-12-01-16, 22); Tình trạng, lọc, sắp, phân trang ở máy chủ (R-12-01-6, 18).
/// Chỉ đọc: không khoá, không nhật ký, không sự kiện (R-12-01-23).
/// </summary>
public partial class StockService
{
    private static readonly string[] _inventorySortable = ["ProductCode", "ProductName", "Stock"];

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Bộ lọc sai (kho Id ≤ 0, quá 100 kho, kho khách sạn khác, Tình trạng ngoài năm giá trị) ⇒ «Bộ lọc không hợp lệ.», không đọc. Trang vượt tổng ⇒ rỗng kèm tổng.
    /// [Side-effect] Một GROUP BY trên sổ (+ một khi cộng các kho để biết sản phẩm đã có dòng), một đọc sản phẩm, một đọc đơn vị, một đọc kho.
    /// </remarks>
    public async Task<APIResponse<List<StockInventoryDTO>>> SearchInventory(StockInventorySearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var levels = ParseLevels(command.Level);
            if (levels is null || !await WarehousesValidAsync(command.WarehouseId, ct))
                return APIResponseWith<List<StockInventoryDTO>>.WithMessage(false, StockTransferRules.MsgFilterInvalid);

            var rows = await InventoryRowsAsync(command, ct);
            if (levels.Count > 0)
                rows = rows.Where(x => levels.Contains(x.Level)).ToList();

            // Tên cột sắp chuẩn hoá về đúng tên khai báo (không phân biệt hoa thường) — FE gửi "productName" hay "ProductName" đều sắp đúng.
            var valid = ListStandard.ValidateSortBy(command.SortBy, _inventorySortable);
            var sortBy = _inventorySortable.FirstOrDefault(x => string.Equals(x, valid, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
            var ascending = string.IsNullOrEmpty(sortBy) || ListStandard.IsAscending(command.SortType);
            IOrderedEnumerable<StockInventoryDTO> ordered = sortBy switch
            {
                "ProductName" => ascending ? rows.OrderBy(x => x.ProductName, StringComparer.OrdinalIgnoreCase) : rows.OrderByDescending(x => x.ProductName, StringComparer.OrdinalIgnoreCase),
                "Stock" => ascending ? rows.OrderBy(x => x.Stock) : rows.OrderByDescending(x => x.Stock),
                _ => ascending ? rows.OrderBy(x => x.ProductCode, StringComparer.OrdinalIgnoreCase) : rows.OrderByDescending(x => x.ProductCode, StringComparer.OrdinalIgnoreCase),
            };
            var sorted = ordered.ThenBy(x => x.ProductCode, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.WarehouseName, StringComparer.OrdinalIgnoreCase).ToList();
            var (page, size) = Paging(command.PageIndex, command.PageSize);
            var data = sorted.Skip((page - 1) * size).Take(size).ToList();
            return APIResponse<List<StockInventoryDTO>>.CreatePaged(data, sorted.Count, size, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockInventoryDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Cùng tập dòng với <see cref="SearchInventory"/> nhưng KHÔNG áp bộ lọc Tình trạng; chip theo thứ tự giá trị (StatusCountBuilder.BuildAllValues). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EStockLevel>>>> CountInventory(StockInventorySearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (!await WarehousesValidAsync(command.WarehouseId, ct))
                return APIResponseWith<List<StatusCountDTO<EStockLevel>>>.WithMessage(false, StockTransferRules.MsgFilterInvalid);
            var rows = await InventoryRowsAsync(command, ct);
            var counts = rows.GroupBy(x => x.Level).ToDictionary(g => g.Key, g => g.Count());
            return APIResponseWith<List<StatusCountDTO<EStockLevel>>>.StatusOk(StatusCountBuilder.BuildAllValues(counts));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EStockLevel>>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: dựng MỌI dòng tồn (chưa lọc Tình trạng) theo R-12-01-5 / 11 / 12: cộng các kho ⇒ mỗi sản phẩm theo dõi kho HOẶC đã có dòng sổ (tồn 0 khi không có dòng ở các kho chọn);
    /// theo từng kho ⇒ chỉ cặp (kho, sản phẩm) có dòng tới ngày tra. Ngày tra trống ⇒ ngày hệ thống; chưa có ngày hệ thống ⇒ mọi dòng (R-12-01-9).
    /// Trả về: danh sách DTO đã có Tình trạng. Tác dụng phụ: chỉ đọc.
    /// R88-OK (decisions #9): nạp TẬP sản phẩm của MỘT khách sạn (danh mục, cỡ trăm–nghìn dòng) + một GROUP BY trên sổ rồi lọc / sắp / phân trang trong bộ nhớ — Tình trạng là giá trị TÍNH RA nên không lọc được ở SQL;
    /// sổ không bao giờ nạp dòng thô. Đo thấy chậm ⇒ bảng đệm dựng lại được EP-06 (R-12-01-22), không đổi hợp đồng API.
    /// </summary>
    private async Task<List<StockInventoryDTO>> InventoryRowsAsync(StockInventorySearchCommand command, CancellationToken ct)
    {
        var asOf = command.AsOfDate?.ToDateTime(TimeOnly.MinValue) ?? await SystemDateAsync(ct);
        var byWarehouse = command.ByWarehouse == true;
        var warehouseIds = command.WarehouseId is { Count: > 0 } list ? list.Distinct().ToList() : null;
        var totals = await _movements.GetStockTotalsAsync(warehouseIds, asOf, byWarehouse, ct);

        var key = (command.Key ?? string.Empty).Trim().ToLower();
        var productId = command.ProductId;
        var products = (await _products.GetAllAsync(x => (productId == null || x.Id == productId) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)), ct)).ToDictionary(x => x.Id);
        var units = await UnitNamesAsync(products.Values, ct);

        if (byWarehouse)
        {
            var ids = totals.Select(x => x.WarehouseId!.Value).Distinct().ToList();
            var warehouses = ids.Count == 0 ? [] : (await _warehouses.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            return totals
                .Where(x => products.ContainsKey(x.ProductId))
                .Select(x =>
                {
                    var warehouse = warehouses.GetValueOrDefault(x.WarehouseId!.Value);
                    var dto = ToInventoryDto(products[x.ProductId], units, x.Stock, asOf);
                    dto.WarehouseId = x.WarehouseId;
                    dto.WarehouseName = warehouse?.Name ?? string.Empty;
                    dto.WarehouseActive = warehouse?.IsActive ?? true;
                    return dto;
                })
                .ToList();
        }

        // Cộng các kho: sản phẩm theo dõi kho, hoặc đã có ít nhất một dòng sổ (bất kỳ kho / ngày — R-12-01-5).
        var stock = totals.ToDictionary(x => x.ProductId, x => x.Stock);
        var moved = warehouseIds is null && asOf is null
            ? stock.Keys.ToHashSet()
            : (await _movements.GetStockTotalsAsync(null, null, false, ct)).Select(x => x.ProductId).ToHashSet();
        return products.Values
            .Where(x => x.UseWarehouse || moved.Contains(x.Id))
            .Select(x => ToInventoryDto(x, units, stock.GetValueOrDefault(x.Id), asOf))
            .ToList();
    }

    /// <summary>Sản phẩm + tồn ⇒ dòng M1 kèm đơn vị, ngưỡng của SẢN PHẨM và Tình trạng (R-12-01-7, 13, 14).</summary>
    private static StockInventoryDTO ToInventoryDto(Product product, Dictionary<int, string> units, decimal stock, DateTime? asOf) => new()
    {
        ProductId = product.Id, ProductCode = product.Code, ProductName = product.Name, ProductActive = product.Status, UseWarehouse = product.UseWarehouse,
        UnitName = units.GetValueOrDefault(product.UnitId, string.Empty), Stock = stock, MinimumInventory = product.MinimumInventory, MaximumInventory = product.MaximumInventory,
        Level = StockRules.Level(product.UseWarehouse, stock, product.MinimumInventory, product.MaximumInventory), AsOfDate = asOf,
    };

    /// <summary>Đổi danh sách số sang Tình trạng; giá trị ngoài enum ⇒ null (bộ lọc sai). Rỗng / null ⇒ danh sách rỗng (= tất cả).</summary>
    private static List<EStockLevel>? ParseLevels(List<int>? values)
    {
        if (values is not { Count: > 0 })
            return [];
        if (values.Any(x => !Enum.IsDefined(typeof(EStockLevel), (byte)Math.Clamp(x, 0, 255)) || x is < 0 or > 255))
            return null;
        return values.Select(x => (EStockLevel)(byte)x).Distinct().ToList();
    }
}

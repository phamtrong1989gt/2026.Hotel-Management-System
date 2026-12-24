using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-15-09 Báo cáo tồn kho của <see cref="OperationsReportService"/> (R-15-09-6…23): tồn tại ngày tra qua GROUP BY có sẵn của #38 (<c>GetStockTotalsAsync</c> — VW-13), Nhập / Xuất / Điều chỉnh của kỳ chiếu cột rồi cộng
/// (decisions #5), phép kiểm công thức tồn, Tình trạng theo <see cref="StockRules.Level"/> (thứ tự xét của MOD-12), hộp biến động M8. Chỉ đọc; không ReadMark (R-15-09-24).
/// </summary>
public partial class OperationsReportService
{
    /// <inheritdoc />
    public Task<APIResponse<OperationsReportPageDTO<OperationsReportStockRowDTO>>> GetStock(OperationsReportStockQuery query, CancellationToken ct = default)
        => RunAsync("GetStock", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            return APIResponseWith<OperationsReportPageDTO<OperationsReportStockRowDTO>>.StatusOk(
                await BuildStockAsync(query.FromDate, query.ToDate, query.WarehouseIds, query.Keyword, query.OnlyWarning, query.PageIndex, query.PageSize, token));
        }, ct, query);

    /// <inheritdoc />
    /// <remarks>[Rule] Kỳ một ngày (D, D), không lọc Kho / từ khoá, chỉ dòng cảnh báo, mọi dòng (R-15-10-40). [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<OperationsReportStockWarningDTO>> GetStockWarnings(CancellationToken ct = default)
        => RunAsync("GetStockWarnings", async token =>
        {
            var systemDate = await RequireSystemDateAsync(token);
            var page = await BuildStockAsync(systemDate, systemDate, null, null, onlyWarning: true, 1, 0, token);
            return APIResponseWith<OperationsReportStockWarningDTO>.StatusOk(new OperationsReportStockWarningDTO
            {
                BelowMinimum = page.Rows.Count(x => x.Level == EStockLevel.BelowMinimum),
                Negative = page.Rows.Count(x => x.Level == EStockLevel.Negative),
            });
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] Sản phẩm / kho không thuộc khách sạn ⇒ NOT_FOUND (R-15-09-3); dòng của sản phẩm trong kỳ (+ kho đã chọn), sắp Date rồi Id; Giao dịch liên kết theo lô ≤ 100 mã dòng chi tiết. [Side-effect] Chỉ đọc.</remarks>
    public Task<APIResponse<List<OperationsReportStockMovementRowDTO>>> GetStockMovements(OperationsReportStockMovementQuery query, CancellationToken ct = default)
        => RunAsync("GetStockMovements", async token =>
        {
            OperationsReportRules.ValidatePage(query.PageIndex, query.PageSize);
            var systemDate = await RequireSystemDateAsync(token);
            var (from, to) = OperationsReportRules.ValidateRange(query.FromDate, query.ToDate, systemDate, OperationsReportRules.MsgStockAfterSystem);
            var warehouses = await RequireWarehousesAsync(query.WarehouseIds, token);
            var productId = query.ProductId;
            if (!await _products.AnyAsync(x => x.Id == productId, token))
                throw new OperationsReportException(OperationsReportRules.CodeNotFound, OperationsReportRules.MsgNotFound, nameof(query.ProductId));
            var ids = warehouses.Keys.ToList();
            var end = to.AddDays(1);
            var paged = await _movements.SearchPagedAsync(query.PageIndex, query.PageSize,
                predicate: x => x.ProductId == productId && x.Date >= from && x.Date < end && (ids.Count == 0 || ids.Contains(x.WarehouseId)),
                orderBy: q => q.OrderBy(x => x.Date).ThenBy(x => x.Id), cancellationToken: token);   // phân trang + đếm ở CSDL (review #47 major 4)
            var page = paged.Data ?? [];
            var itemIds = page.Where(x => x.ReferenceTransactionItemId is not null).Select(x => x.ReferenceTransactionItemId!.Value).ToList();
            var links = new Dictionary<int, int>();
            foreach (var batch in Batches(itemIds))
                foreach (var item in await _transactionItems.GetAllAsync(x => batch.Contains(x.Id), token))
                    links[item.Id] = item.TransactionId;
            var names = warehouses.Count > 0 ? warehouses : (await _warehouses.GetAllAsync(token)).ToDictionary(x => x.Id);
            var rows = page.Select(x => new OperationsReportStockMovementRowDTO
            {
                Id = x.Id, Date = x.Date, Type = x.Type, TypeLabel = OperationsReportRules.MovementLabel(x.Type, x.StockReceiptId != null), WarehouseName = names.GetValueOrDefault(x.WarehouseId)?.Name ?? string.Empty,
                Quantity = x.Quantity, Note = x.Note, TransactionId = x.ReferenceTransactionItemId is { } item && links.TryGetValue(item, out var tx) ? tx : null, CreatedUser = x.CreatedUser, CreatedDate = x.CreatedDate,
            }).ToList();
            await _userMapping.MapUserObjectsAsync<OperationsReportStockMovementRowDTO, MinApplicationUserDTO>(rows);
            return APIResponse<List<OperationsReportStockMovementRowDTO>>.CreatePaged(rows, paged.Total, query.PageSize, query.PageIndex);
        }, ct, query);

    /// <summary>
    /// Hàm làm gì: dựng bảng tồn (R-15-09-10…19): Đầu kỳ = tồn tại Từ − 1, Cuối kỳ = tồn tại Đến (VW-13), Nhập / Xuất / Điều chỉnh của kỳ; phép kiểm Cuối = Đầu + Nhập + Điều chỉnh − Xuất (sai ⇒ REPORT_FAILED);
    /// ô Kho trống ⇒ mỗi sản phẩm thuộc tập R-15-09-16 một dòng; có chọn ⇒ cặp (kho, sản phẩm) có dòng sổ tới Đến ngày; Tìm kiếm + Chỉ cảnh báo ở máy chủ; sắp mã sản phẩm, mã kho; KHÔNG hàng Tổng.
    /// Tác dụng phụ: hai GROUP BY tồn + một đọc kỳ (chiếu bốn cột) + đọc sản phẩm / đơn vị / kho.
    /// </summary>
    /// <param name="fromDate">Từ ngày.</param>
    /// <param name="toDate">Đến ngày.</param>
    /// <param name="warehouseIds">Kho.</param>
    /// <param name="keyword">Tìm kiếm.</param>
    /// <param name="onlyWarning">Chỉ cảnh báo.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (0 = mọi dòng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang báo cáo.</returns>
    private async Task<OperationsReportPageDTO<OperationsReportStockRowDTO>> BuildStockAsync(DateTime? fromDate, DateTime? toDate, List<int>? warehouseIds, string? keyword, bool onlyWarning,
        int pageIndex, int pageSize, CancellationToken ct)
    {
        var systemDate = await RequireSystemDateAsync(ct);
        var (from, to) = OperationsReportRules.ValidateRange(fromDate, toDate, systemDate, OperationsReportRules.MsgStockAfterSystem);
        var warehouses = await RequireWarehousesAsync(warehouseIds, ct);
        var key = OperationsReportRules.NormalizeKeyword(keyword);
        var dataAt = Now();
        var byWarehouse = warehouses.Count > 0;
        var ids = byWarehouse ? warehouses.Keys.ToList() : null;
        var opening = (await _movements.GetStockTotalsAsync(ids, from.AddDays(-1), byWarehouse, ct)).ToDictionary(x => (x.ProductId, x.WarehouseId), x => x.Stock);
        var closing = (await _movements.GetStockTotalsAsync(ids, to, byWarehouse, ct)).ToDictionary(x => (x.ProductId, x.WarehouseId), x => x.Stock);
        var end = to.AddDays(1);
        var filterIds = ids ?? [];
        if (await _movements.CountAsync(x => x.Date >= from && x.Date < end && (filterIds.Count == 0 || filterIds.Contains(x.WarehouseId)), ct) > ScanLimitMovements)
            throw TooHeavy();   // A-131 mục 2: đếm ở CSDL TRƯỚC khi đọc biến động của kỳ (review #47 blocker 2)
        var period = await _movements.SearchAsync(predicate: x => x.Date >= from && x.Date < end && (filterIds.Count == 0 || filterIds.Contains(x.WarehouseId)), orderBy: q => q.OrderBy(x => x.Id),
            select: x => new StockMovement { ProductId = x.ProductId, WarehouseId = x.WarehouseId, Type = x.Type, Quantity = x.Quantity, StockReceiptId = x.StockReceiptId }, cancellationToken: ct);
        // A-197 (R-12-03-28): dòng Export đối ứng của HUỶ phiếu nhập KHÔNG tính vào cột Xuất mà TRỪ khỏi cột Nhập (Nhập = ΣImport − Σ huỷ nhập); công thức Đầu + Nhập + Điều chỉnh − Xuất = Cuối vẫn đúng.
        var receiptCancelled = period.Where(x => x.Type == EStockMovementType.Export && x.StockReceiptId != null)
            .GroupBy(x => (x.ProductId, WarehouseId: byWarehouse ? x.WarehouseId : (int?)null)).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var sums = period.Where(x => !(x.Type == EStockMovementType.Export && x.StockReceiptId != null)).GroupBy(x => (x.ProductId, WarehouseId: byWarehouse ? x.WarehouseId : (int?)null, x.Type)).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var moved = period.Select(x => (x.ProductId, WarehouseId: byWarehouse ? x.WarehouseId : (int?)null)).ToHashSet();
        var products = (await _products.GetAllAsync(ct)).ToDictionary(x => x.Id);
        var unitIds = products.Values.Select(x => x.UnitId).Distinct().ToList();
        var units = unitIds.Count == 0 ? [] : (await _units.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);

        var keys = byWarehouse
            ? closing.Keys.Where(k => products.ContainsKey(k.ProductId)).ToList()
            : products.Values.Where(p => p.UseWarehouse || closing.GetValueOrDefault((p.Id, null)) != 0 || moved.Contains((p.Id, null))).Select(p => (ProductId: p.Id, WarehouseId: (int?)null)).ToList();
        var rows = new List<OperationsReportStockRowDTO>();
        foreach (var k in keys)
        {
            ct.ThrowIfCancellationRequested();
            var product = products[k.ProductId];
            if (!OperationsReportMath.Matches(key, product.Code, product.Name))
                continue;
            var row = StockRow(product, k.WarehouseId is { } w ? warehouses.GetValueOrDefault(w) : null, units.GetValueOrDefault(product.UnitId, string.Empty), opening.GetValueOrDefault(k), closing.GetValueOrDefault(k),
                sums.GetValueOrDefault((k.ProductId, k.WarehouseId, EStockMovementType.Import)) - receiptCancelled.GetValueOrDefault((k.ProductId, k.WarehouseId)), sums.GetValueOrDefault((k.ProductId, k.WarehouseId, EStockMovementType.Export)),
                sums.GetValueOrDefault((k.ProductId, k.WarehouseId, EStockMovementType.Adjustment)), moved.Contains(k));
            if (!onlyWarning || row.Level != EStockLevel.Normal)
                rows.Add(row);
        }

        var sorted = rows.OrderBy(x => x.ProductCode, StringComparer.Ordinal)
            .ThenBy(x => x.WarehouseId is { } w && warehouses.TryGetValue(w, out var wh) ? wh.Code : string.Empty, StringComparer.Ordinal).ToList();
        var range = $"Từ ngày: {OperationsReportRules.Day(from)}; Đến ngày: {OperationsReportRules.Day(to)}";
        var flags = (key is null ? string.Empty : "; Tìm kiếm: có nhập") + (onlyWarning ? "; Chỉ hiện sản phẩm có cảnh báo" : string.Empty);
        var filter = range + (byWarehouse ? $"; Kho: {string.Join(",", warehouses.Keys.Order())}" : string.Empty) + flags;
        var shown = range + (byWarehouse ? $"; Kho: {ReportFilterText.Names(warehouses.Keys, warehouses.ToDictionary(x => x.Key, x => x.Value.Name))}" : string.Empty) + flags;
        return new OperationsReportPageDTO<OperationsReportStockRowDTO>
        {
            Header = await HeaderAsync(EOperationsReportKind.Stock, filter, systemDate, dataAt, ct, shown), Rows = Slice(sorted, pageIndex, pageSize), TotalRows = sorted.Count, PageIndex = pageIndex, PageSize = pageSize,
            Notes = byWarehouse ? [OperationsReportRules.MsgThresholdNote] : [],
        };
    }

    /// <summary>
    /// Hàm làm gì: MỘT dòng tồn + phép kiểm công thức (R-15-09-12) + Tình trạng tại Đến ngày theo thứ tự xét của MOD-12 (R-15-09-17); Bình thường ⇒ nhãn trống. Tác dụng phụ: ném REPORT_FAILED khi lệch.
    /// </summary>
    /// <param name="product">Sản phẩm.</param>
    /// <param name="warehouse">Kho của dòng (null = mọi kho).</param>
    /// <param name="unitName">Đơn vị tính.</param>
    /// <param name="opening">Tồn đầu kỳ.</param>
    /// <param name="closing">Tồn cuối kỳ.</param>
    /// <param name="import">Nhập (đã trừ số huỷ phiếu nhập).</param>
    /// <param name="export">Xuất (không gồm dòng huỷ phiếu nhập).</param>
    /// <param name="adjustment">Điều chỉnh.</param>
    /// <param name="hasMovement">Có biến động trong kỳ.</param>
    /// <returns>Dòng.</returns>
    internal static OperationsReportStockRowDTO StockRow(Product product, Warehouse? warehouse, string unitName, decimal opening, decimal closing, decimal import, decimal export, decimal adjustment, bool hasMovement)
    {
        OperationsReportMath.EnsureEqual("StockClosing", opening + import + adjustment - export, closing);
        var level = StockRules.Level(product.UseWarehouse, closing, product.MinimumInventory, product.MaximumInventory);
        return new OperationsReportStockRowDTO
        {
            ProductId = product.Id, ProductCode = product.Code, ProductName = product.Name, WarehouseId = warehouse?.Id, WarehouseName = warehouse?.Name, UnitName = unitName,
            Opening = opening, Import = import, Export = export, Adjustment = adjustment, Closing = closing, MinimumInventory = product.MinimumInventory, MaximumInventory = product.MaximumInventory,
            Level = level, LevelLabel = level == EStockLevel.Normal ? null : level.ToDisplayName(), HasMovement = hasMovement,
        };
    }

    /// <summary>Hàm làm gì: ô Kho (R-15-09-9): ≤ 100, Id &gt; 0, mọi kho thuộc khách sạn (đọc THEO ĐIỀU KIỆN; thiếu ⇒ NOT_FOUND cho cả yêu cầu). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="warehouseIds">Kho gửi lên.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kho đã chọn (rỗng = mọi kho).</returns>
    private async Task<Dictionary<int, Warehouse>> RequireWarehousesAsync(List<int>? warehouseIds, CancellationToken ct)
    {
        var ids = (warehouseIds ?? []).Distinct().ToList();
        if (ids.Count > OperationsReportRules.MaxWarehouses || ids.Any(x => x <= 0))
            throw new OperationsReportException(OperationsReportRules.CodeParamInvalid, OperationsReportRules.MsgParamInvalid, "WarehouseIds");
        if (ids.Count == 0)
            return [];
        var found = (await _warehouses.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        if (found.Count != ids.Count)
            throw new OperationsReportException(OperationsReportRules.CodeNotFound, OperationsReportRules.MsgNotFound, "WarehouseIds");
        return found;
    }
}

using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên nhận K59 của MOD-12 (F-12-05 R-12-05-1…19) cài <see cref="IFolioStockSink"/>: ghi dòng kho TỰ SINH trong CÙNG giao dịch ghi tiền của Folio (TX-05 / TX-07 / TX-21).
/// <list type="bullet">
/// <item>Giao dịch đảo dấu (<c>ReferentType</c> 1) ⇒ EV-06: đảo từng dòng kho tự sinh của mọi dòng chi tiết của giao dịch GỐC vào CHÍNH kho của dòng kho gốc (R-12-05-10, 11).</item>
/// <item>Khác ⇒ EV-05: dòng dương của sản phẩm theo dõi kho ⇒ Export ở kho của dòng chi tiết (trống ⇒ Kho chính) (R-12-05-4, 8); dòng âm của giao dịch Edit mà giao dịch gốc đã Export cùng sản phẩm ⇒ Import (R-12-05-5, 6, 7).</item>
/// </list>
/// Thứ tự: <c>ProductId</c> tăng dần rồi mã dòng chi tiết (R-12-05-16); khoá độc quyền <c>Product</c> do lệnh Folio lấy TRƯỚC qua <see cref="LockProductsAsync"/> (hợp sản phẩm, Id tăng dần — R-12-05-16, 19), bên nhận KHÔNG tự khoá ngoài tập đó; cặp (<c>Type</c>, <c>ReferenceTransactionItemId</c>) đã có ⇒ bỏ qua (R-12-05-17); tồn &lt; 0 sau dòng ghi ⇒ EV-13 (R-12-05-15).
/// KHÔNG chặn vì tồn (R-12-05-14); KHÔNG ghi nhật ký riêng (R-12-05-42). Lỗi ⇒ <see cref="FolioAbortException"/> ⇒ Folio hoàn cả giao dịch (R-12-05-13).
/// </summary>
public sealed class StockFolioSink : IFolioStockSink
{
    private readonly ILogger<StockFolioSink> _logger;
    private readonly IStockMovementRepository _movements;
    private readonly IProductRepository _products;
    private readonly IWarehouseRepository _warehouses;
    private readonly ITransactionItemRepository _items;
    private readonly ITimeSystemView _timeSystem;
    private readonly IStockTransferRowLock _rowLock;
    private readonly IEventPublisher _events;

    /// <summary>Sản phẩm đã khoá trước trong lệnh Folio hiện tại (bên nhận là Scoped — một request một lệnh).</summary>
    private readonly HashSet<int> _locked = [];

    /// <summary>Khởi tạo bên nhận. Tham số: các phụ thuộc DI (repository có phạm vi, khoá hàng MOD-12, VW-01, bộ phát sự kiện).</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="movements">Sổ kho.</param>
    /// <param name="products">Sản phẩm.</param>
    /// <param name="warehouses">Kho.</param>
    /// <param name="items">Dòng chi tiết giao dịch (giao dịch gốc).</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="rowLock">Khoá hàng của MOD-12 (một chỗ SQL — dùng lại của #40).</param>
    /// <param name="events">Bộ phát EV-13.</param>
    public StockFolioSink(
        ILogger<StockFolioSink> logger, IStockMovementRepository movements, IProductRepository products, IWarehouseRepository warehouses, ITransactionItemRepository items,
        ITimeSystemView timeSystem, IStockTransferRowLock rowLock, IEventPublisher events)
    {
        _logger = logger;
        _movements = movements;
        _products = products;
        _warehouses = warehouses;
        _items = items;
        _timeSystem = timeSystem;
        _rowLock = rowLock;
        _events = events;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Tập khoá = sản phẩm trong <paramref name="productIds"/> đang theo dõi kho HOẶC đã có dòng kho tự sinh (dòng đảo / trả hàng ghi theo dòng gốc kể cả khi cờ đã tắt — R-12-05-11, 12); khoá theo Id TĂNG DẦN,
    /// sản phẩm đã khoá trong cùng lệnh không khoá lại (Replace: hợp cũ + mới, MỘT lần). Sản phẩm khách sạn khác không thấy (repository có phạm vi) ⇒ không khoá; bên nhận sẽ từ chối khi ghi.
    /// </remarks>
    public async Task LockProductsAsync(IReadOnlyCollection<int> productIds, TimeSpan timeout, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(productIds);
        var ids = productIds.Where(x => x > 0).Distinct().ToList();
        if (ids.Count == 0)
            return;
        var tracked = (await _products.GetAllAsync(x => ids.Contains(x.Id) && x.UseWarehouse, ct)).Select(x => x.Id);
        var moved = await _movements.SearchAsync(predicate: x => ids.Contains(x.ProductId) && x.ReferenceTransactionItemId != null, select: x => x.ProductId, cancellationToken: ct);
        try
        {
            foreach (var id in tracked.Concat(moved).Distinct().Order())
            {
                if (_locked.Contains(id))
                    continue;
                if (await _rowLock.LockProductAsync(id, timeout, ct))
                    _locked.Add(id);
            }
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Ghi kho tự động: chờ khoá sản phẩm quá hạn");
            throw new FolioAbortException(FolioRules.CodeErrBusy, FolioRules.MsgErrBusy);
        }
    }

    /// <inheritdoc />
    public async Task OnTransactionInsertedAsync(Transaction row, IReadOnlyList<TransactionItem> items, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(items);
        if (row.ReferentType == StockRules.ReferentCreateCancel)
        {
            if (row.ReferentId is { } originId)
                await ReverseAsync(row, originId, ct);
            return;
        }

        if (items.Count == 0)
            return;
        await RecordAsync(row, items, ct);
    }

    /// <summary>EV-05 (R-12-05-4…9): kiểm ngày payload với VW-01 rồi ghi từng dòng.</summary>
    private async Task RecordAsync(Transaction row, IReadOnlyList<TransactionItem> items, CancellationToken ct)
    {
        var day = row.DateSystem.Date;
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
        if (systemDate is { } current && current != day)
            throw new FolioAbortException(FolioRules.CodeErrDay, StockRules.SinkDayMessage(day, current));

        var lines = items.Where(x => x.Quantity != 0).OrderBy(x => x.ProductId).ThenBy(x => x.Id).ToList();
        if (lines.Count == 0)
            return;
        var exportedByOrigin = lines.Any(x => x.Quantity < 0) && row.ReferentType == StockRules.ReferentEdit && row.ReferentId is { } origin
            ? await ExportedProductsAsync(origin, ct)
            : [];
        int? mainId = null;

        foreach (var line in lines)
        {
            var product = await ReadProductAsync(row, line.ProductId, ct);
            if (line.Quantity > 0)
            {
                if (!product.UseWarehouse)
                    continue;   // R-12-05-7: dòng bán của sản phẩm không theo dõi kho — bỏ qua, không lỗi
                mainId ??= await MainWarehouseIdAsync(ct);
                var warehouseId = await RequireWarehouseAsync(line.WarehouseId ?? mainId, ct);
                await WriteAsync(row, line.ProductId, warehouseId, EStockMovementType.Export, line.Quantity, line.Id, null, ct);
                continue;
            }

            // Dòng âm: chỉ khi giao dịch Edit và giao dịch gốc đã sinh Export cho CÙNG sản phẩm (R-12-05-5, 6, 7); không xét cờ hiện tại.
            if (row.ReferentType != StockRules.ReferentEdit || row.ReferentId is not { } originId || !exportedByOrigin.Contains(line.ProductId))
                continue;
            mainId ??= await MainWarehouseIdAsync(ct);
            var returnWarehouse = await RequireWarehouseAsync(line.WarehouseId ?? mainId, ct);
            await WriteAsync(row, line.ProductId, returnWarehouse, EStockMovementType.Import, Math.Abs(line.Quantity), line.Id, StockRules.PartialReturnNote(originId), ct);
        }
    }

    /// <summary>EV-06 (R-12-05-10, 11): đảo dòng kho tự sinh của từng dòng chi tiết của giao dịch gốc.</summary>
    private async Task ReverseAsync(Transaction reversal, int originId, CancellationToken ct)
    {
        var originals = (await _items.GetAllAsync(x => x.TransactionId == originId && x.Quantity != 0, ct)).OrderBy(x => x.ProductId).ThenBy(x => x.Id).ToList();
        if (originals.Count == 0)
            return;
        var ids = originals.Select(x => x.Id).ToList();
        var movements = await _movements.GetAllAsync(x => x.ReferenceTransactionItemId != null && ids.Contains(x.ReferenceTransactionItemId.Value), ct);
        foreach (var item in originals)
        {
            var forward = item.Quantity > 0 ? EStockMovementType.Export : EStockMovementType.Import;
            var original = movements.FirstOrDefault(x => x.ReferenceTransactionItemId == item.Id && x.Type == forward);
            if (original is null)
                continue;   // R-12-05-11: dòng chi tiết chưa sinh dòng kho gốc ⇒ không đảo (tồn không tăng ảo)
            await ReadProductAsync(reversal, original.ProductId, ct);
            var counter = forward == EStockMovementType.Export ? EStockMovementType.Import : EStockMovementType.Export;
            await WriteAsync(reversal, original.ProductId, original.WarehouseId, counter, original.Quantity, item.Id, StockRules.CancelNote(reversal.Id), ct);
        }
    }

    /// <summary>Ghi MỘT dòng tự sinh (bỏ qua khi cặp (Type, ReferenceTransactionItemId) đã có — R-12-05-17) rồi kiểm tồn âm ⇒ EV-13 (R-12-05-15).</summary>
    private async Task WriteAsync(Transaction row, int productId, int warehouseId, EStockMovementType type, decimal quantity, int referenceItemId, string? note, CancellationToken ct)
    {
        RequireLocked(productId);
        if (await _movements.AnyAsync(x => x.Type == type && x.ReferenceTransactionItemId == referenceItemId, ct))
            return;
        var day = row.DateSystem.Date;
        var movement = new StockMovement
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            Type = type,
            Quantity = quantity,
            Date = day,
            ReferenceTransactionItemId = referenceItemId,
            TransferId = null,
            Note = note,
            CreatedDate = AppClock.Now,
            CreatedUser = row.CreatedUser,   // người thực hiện trên phong bì; thiếu ⇒ 0 = Hệ thống (R-12-05-18, A-59)
        };
        await _movements.AddAsync(movement, ct);
        await _movements.SaveChangesAsync(ct);

        var after = (await _movements.GetStockByWarehouseAsync(productId, [warehouseId], day, ct)).GetValueOrDefault(warehouseId);
        if (after < 0)
            await _events.PublishAsync(new StockNegativeEvent(row.HotelId, productId, warehouseId, after, day, movement.Id), ct);
    }

    /// <summary>
    /// Hàm làm gì: đọc sản phẩm của dòng (khoá đã lấy trước ở <see cref="LockProductsAsync"/>); khác khách sạn của giao dịch / không còn ⇒ làm hỏng giao dịch ghi tiền (R-12-05-3, 13).
    /// Tham số: <paramref name="row"/> — giao dịch; <paramref name="productId"/>; <paramref name="ct"/>. Trả về: sản phẩm. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="row">Giao dịch vừa ghi.</param>
    /// <param name="productId">Sản phẩm.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Sản phẩm.</returns>
    private async Task<Product> ReadProductAsync(Transaction row, int productId, CancellationToken ct)
    {
        var product = await _products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken: ct);
        if (product is null || product.HotelId != row.HotelId)
            throw new FolioAbortException(StockRules.CodeHotelMismatch, StockRules.MsgHotelMismatch);
        return product;
    }

    /// <summary>
    /// Kho của dòng chi tiết phải thuộc khách sạn (kể cả đã Ngừng sử dụng — R-12-05-8); không có kho nào (dòng không mang kho, khách sạn không có Kho chính) ⇒ <see cref="StockRules.CodeNoWarehouse"/>;
    /// có Id mà không thấy ở khách sạn ⇒ <see cref="StockRules.CodeHotelMismatch"/>; cả hai làm hỏng giao dịch ghi tiền (không chặn vì tồn — R-12-05-14).
    /// </summary>
    private async Task<int> RequireWarehouseAsync(int? warehouseId, CancellationToken ct)
    {
        if (warehouseId is not { } id)
            throw new FolioAbortException(StockRules.CodeNoWarehouse, StockRules.MsgNoWarehouse);
        if (!await _warehouses.AnyAsync(x => x.Id == id, ct))
            throw new FolioAbortException(StockRules.CodeHotelMismatch, StockRules.MsgHotelMismatch);
        return id;
    }

    /// <summary>Id Kho chính (<c>KHO_CHINH</c>) của khách sạn — kho mặc định khi dòng chi tiết không mang kho (R-12-05-8); không có ⇒ null.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Id Kho chính hoặc null.</returns>
    private async Task<int?> MainWarehouseIdAsync(CancellationToken ct)
        => (await _warehouses.FirstOrDefaultAsync(x => x.Code == Warehouse.MainWarehouseCode, cancellationToken: ct))?.Id;

    /// <summary>Sản phẩm mà giao dịch gốc đã sinh dòng Export tự sinh (R-12-05-6: chỉ dòng kho của CHÍNH giao dịch gốc).</summary>
    private async Task<HashSet<int>> ExportedProductsAsync(int originId, CancellationToken ct)
    {
        var originItems = await _items.GetAllAsync(x => x.TransactionId == originId && x.Quantity > 0, ct);
        var ids = originItems.Select(x => x.Id).ToList();
        if (ids.Count == 0)
            return [];
        var exported = (await _movements.GetAllAsync(x => x.Type == EStockMovementType.Export && x.ReferenceTransactionItemId != null && ids.Contains(x.ReferenceTransactionItemId.Value), ct))
            .Select(x => x.ReferenceTransactionItemId!.Value).ToHashSet();
        return originItems.Where(x => exported.Contains(x.Id)).Select(x => x.ProductId).ToHashSet();
    }

    /// <summary>
    /// Hàm làm gì: chặn ghi dòng kho cho sản phẩm CHƯA được khoá trước ở <see cref="LockProductsAsync"/> (R-12-05-19: bên nhận không lấy khoá Product ngoài tập lệnh Folio đã giữ). Tham số: <paramref name="productId"/>.
    /// Trả về: không. Tác dụng phụ: thiếu khoá ⇒ ném <see cref="InvalidOperationException"/> (lỗi lập trình ở điểm gọi Folio — fail-closed, Folio hoàn cả giao dịch).
    /// </summary>
    /// <param name="productId">Sản phẩm sắp ghi dòng kho.</param>
    private void RequireLocked(int productId)
    {
        if (!_locked.Contains(productId))
            throw new InvalidOperationException($"Ghi kho tự động: sản phẩm {productId} chưa được khoá trước bởi lệnh Folio (R-12-05-16 / 19).");
    }
}

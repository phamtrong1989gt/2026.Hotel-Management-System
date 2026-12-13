using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ THU VƯỚNG dùng chung của MOD-12 (F-12-05): bốn kiểm của GATE-05 (NA-21 phần kho, NA-27, NA-28, NA-29 — R-12-05-27…35) và kiểm GATE-06 (R-12-05-25, 26). Kiểm của cổng (<c>Stock*NightAuditCheck</c>) và tab
/// Kiểm toàn vẹn kho (R-12-05-38) gọi CÙNG hàm nên «chạy lại đúng truy vấn của kiểm». CHỈ ĐỌC: không khoá, không ghi, không phát sự kiện (R-12-05-29). Mọi truy vấn qua repository CÓ PHẠM VI (khách sạn của request / lời gọi — H1).
/// Mỗi kiểm là truy vấn dạng tập theo khách sạn (không lặp truy vấn theo từng đối tượng — R-12-05-28).
/// </summary>
public sealed class StockIntegrityCollector
{
    /// <summary>Mã kiểm NA-21 (phần kho).</summary>
    public const string CheckWrongDate = "NA-21";

    /// <summary>Mã kiểm NA-27.</summary>
    public const string CheckPendingCount = "NA-27";

    /// <summary>Mã kiểm NA-28.</summary>
    public const string CheckNegative = "NA-28";

    /// <summary>Mã kiểm NA-29.</summary>
    public const string CheckMismatch = "NA-29";

    /// <summary>Mã vướng NA-21.</summary>
    public const string IssueWrongDate = "GHI_SAI_NGAY";

    /// <summary>Mã vướng NA-27.</summary>
    public const string IssuePendingCount = "KIEM_KE_TREO";

    /// <summary>Mã vướng NA-28.</summary>
    public const string IssueNegative = "TON_AM";

    /// <summary>Mã vướng NA-29.</summary>
    public const string IssueMismatch = "KHO_LECH_GIAO_DICH";

    /// <summary>Mã vướng GATE-06.</summary>
    public const string IssueNewDay = "KHO_CO_BIEN_DONG_NGAY_MOI";

    /// <summary>Mã module của MOD-12 trong cổng.</summary>
    public const string Module = "MOD-12";

    /// <summary>Bốn mã kiểm của GATE-05, theo thứ tự hiển thị.</summary>
    public static readonly string[] CloseChecks = [CheckWrongDate, CheckPendingCount, CheckNegative, CheckMismatch];

    private readonly IStockMovementRepository _movements;
    private readonly IStockCountRepository _counts;
    private readonly IProductRepository _products;
    private readonly IWarehouseRepository _warehouses;
    private readonly ITransactionRepository _transactions;
    private readonly ITransactionItemRepository _items;

    /// <summary>Khởi tạo bộ thu vướng. Tham số: các repository có phạm vi (sổ kho, phiếu kiểm kê, sản phẩm, kho, giao dịch, dòng chi tiết).</summary>
    /// <param name="movements">Sổ biến động kho.</param>
    /// <param name="counts">Phiếu kiểm kê.</param>
    /// <param name="products">Sản phẩm.</param>
    /// <param name="warehouses">Kho.</param>
    /// <param name="transactions">Giao dịch (MOD-08, chỉ đọc).</param>
    /// <param name="items">Dòng chi tiết giao dịch (MOD-08, chỉ đọc).</param>
    public StockIntegrityCollector(
        IStockMovementRepository movements, IStockCountRepository counts, IProductRepository products, IWarehouseRepository warehouses,
        ITransactionRepository transactions, ITransactionItemRepository items)
    {
        _movements = movements;
        _counts = counts;
        _products = products;
        _warehouses = warehouses;
        _transactions = transactions;
        _items = items;
    }

    /// <summary>
    /// Hàm làm gì: NA-21 phần kho (R-12-05-30, 31) — (a) dòng có <c>Date</c> &gt; D, trừ CẶP dòng tự sinh của giao dịch bán đã huỷ mà cả hai đầu đều &gt; D; (b) dòng có <c>Date</c> &lt; D mà <c>CreatedDate</c> sau <paramref name="lastCloseAt"/> (null ⇒ bỏ (b)).
    /// Tham số: <paramref name="day"/> — D; <paramref name="lastCloseAt"/> — thời điểm Đóng ngày gần nhất. Trả về: các vướng (mức Cảnh báo cần lý do). Tác dụng phụ: hai lần đọc, không ghi.
    /// </summary>
    /// <param name="day">Ngày đang đóng.</param>
    /// <param name="lastCloseAt">Thời điểm dòng Close gần nhất.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Các vướng.</returns>
    public async Task<List<StockIntegrityFinding>> WrongDateAsync(DateTime day, DateTime? lastCloseAt, CancellationToken ct)
    {
        var d = day.Date;
        var result = await FutureRowsAsync(d, ct);
        result.AddRange(await LateRowsAsync(d, lastCloseAt, ct));
        return result;
    }

    /// <summary>
    /// Hàm làm gì: NA-21 phần kho khi Rà soát dữ liệu (R-12-05-37). (a) dòng có <c>Date</c> lớn hơn ngày hệ thống — một lần, ở ngày cuối của khoảng; (b) ngày D đã đóng: dòng mang ngày D ghi sau lần đóng
    /// ngày của D; D là ngày hệ thống (chưa đóng): như Đóng ngày. Ngày đã qua mà không có dòng đóng thì không có mốc để so. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="day">Ngày đang rà soát D.</param>
    /// <param name="systemDate">Ngày hệ thống hiện tại.</param>
    /// <param name="scanToDate">Ngày cuối của khoảng.</param>
    /// <param name="closedAt">Lúc đóng ngày D (null = D chưa đóng).</param>
    /// <param name="lastCloseAt">Lúc đóng ngày gần nhất.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Các vướng.</returns>
    public async Task<List<StockIntegrityFinding>> WrongDateScanAsync(DateTime day, DateTime? systemDate, DateTime? scanToDate, DateTime? closedAt, DateTime? lastCloseAt, CancellationToken ct)
    {
        var d = day.Date;
        var result = d == scanToDate?.Date && systemDate is { } today ? await FutureRowsAsync(today.Date, ct) : [];
        if (closedAt is { } after)
        {
            var next = d.AddDays(1);
            var late = await _movements.SearchAsync(
                predicate: x => x.Date >= d && x.Date < next && x.CreatedDate > after,
                select: x => new { x.Id, x.ProductId, x.Date, x.CreatedUser, x.CreatedDate },
                cancellationToken: ct);
            result.AddRange(late.Select(x => Finding(CheckWrongDate, IssueWrongDate, NightAuditIssueLevel.ReasonWarning,
                $"Dòng kho {Num(x.Id)} mang ngày {Day(x.Date)} nhưng ghi sau lần đóng ngày lúc {after.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}",
                x.Date, x.ProductId, x.Id, x.CreatedUser, x.CreatedDate, LedgerLink(x.ProductId, x.Date))));
        }
        else if (d == systemDate?.Date)
        {
            result.AddRange(await LateRowsAsync(d, lastCloseAt, ct));
        }

        return result;
    }

    /// <summary>Phần (a): dòng kho mang ngày sau <paramref name="d"/>, trừ cặp dòng tự sinh của giao dịch bán đã huỷ.</summary>
    private async Task<List<StockIntegrityFinding>> FutureRowsAsync(DateTime d, CancellationToken ct)
    {
        var future = await _movements.SearchAsync(
            predicate: x => x.Date > d,
            select: x => new { x.Id, x.ProductId, x.Type, x.Date, x.ReferenceTransactionItemId, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct);
        var pairedRefs = future.Where(x => x.ReferenceTransactionItemId != null)
            .GroupBy(x => x.ReferenceTransactionItemId!.Value)
            .Where(g => g.Any(x => x.Type == EStockMovementType.Export) && g.Any(x => x.Type == EStockMovementType.Import))
            .Select(g => g.Key)
            .ToHashSet();
        return future
            .Where(x => x.ReferenceTransactionItemId is not { } r || !pairedRefs.Contains(r))
            .Select(x => Finding(CheckWrongDate, IssueWrongDate, NightAuditIssueLevel.ReasonWarning,
                $"Dòng kho {Num(x.Id)} mang ngày {Day(x.Date)} lớn hơn ngày {Day(d)}", x.Date, x.ProductId, x.Id, x.CreatedUser, x.CreatedDate, LedgerLink(x.ProductId, x.Date)))
            .ToList();
    }

    /// <summary>Phần (b) như Đóng ngày: dòng mang ngày trước <paramref name="d"/> mà ghi sau lần đóng ngày gần nhất (chưa từng đóng ⇒ rỗng).</summary>
    private async Task<List<StockIntegrityFinding>> LateRowsAsync(DateTime d, DateTime? lastCloseAt, CancellationToken ct)
    {
        if (lastCloseAt is not { } closedAt)
            return [];
        var late = await _movements.SearchAsync(
            predicate: x => x.Date < d && x.CreatedDate > closedAt,
            select: x => new { x.Id, x.ProductId, x.Date, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct);
        return late.Select(x => Finding(CheckWrongDate, IssueWrongDate, NightAuditIssueLevel.ReasonWarning,
                $"Dòng kho {Num(x.Id)} mang ngày {Day(x.Date)} trước ngày {Day(d)} nhưng ghi sau lần đóng ngày lúc {closedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}",
                x.Date, x.ProductId, x.Id, x.CreatedUser, x.CreatedDate, LedgerLink(x.ProductId, x.Date)))
            .ToList();
    }

    /// <summary>
    /// Hàm làm gì: NA-27 (R-12-05-32) — phiếu kiểm kê Chờ duyệt (mọi ngày) hoặc Nháp lập trước D. Người thực hiện: người sửa gần nhất (chưa sửa ⇒ người tạo).
    /// Tham số: <paramref name="day"/> — D. Trả về: các vướng (mức Cảnh báo), nhóm theo trạng thái rồi Id. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="day">Ngày đang đóng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Các vướng.</returns>
    public async Task<List<StockIntegrityFinding>> PendingCountsAsync(DateTime day, CancellationToken ct)
    {
        var d = day.Date;
        var rows = await _counts.SearchAsync(
            predicate: x => x.Status == EStockCountStatus.PendingApproval || (x.Status == EStockCountStatus.Draft && x.CountDate < d),
            orderBy: q => q.OrderByDescending(x => x.Status).ThenBy(x => x.Id),
            select: x => new { x.Id, x.Status, x.CountDate, x.Reason, x.CreatedUser, x.CreatedDate, x.UpdatedUser, x.UpdatedDate },
            cancellationToken: ct);
        return rows.Select(x => Finding(CheckPendingCount, IssuePendingCount, NightAuditIssueLevel.Warning,
                x.Status == EStockCountStatus.PendingApproval
                    ? $"Phiếu kiểm kê {Num(x.Id)} ngày {Day(x.CountDate)} đang Chờ duyệt: {x.Reason}"
                    : $"Phiếu kiểm kê {Num(x.Id)} ở trạng thái Nháp lập ngày {Day(x.CountDate)} trước ngày {Day(d)}: {x.Reason}",
                x.CountDate, null, x.Id, x.UpdatedUser ?? x.CreatedUser, x.UpdatedDate ?? x.CreatedDate,
                x.Status == EStockCountStatus.PendingApproval ? "/main/stock-count/approve?id=" + Num(x.Id) : "/main/stock-count?id=" + Num(x.Id)))
            .ToList();
    }

    /// <summary>
    /// Hàm làm gì: NA-28 (R-12-05-33) — cặp (kho, sản phẩm) của sản phẩm theo dõi kho (mọi <c>Status</c>) có tồn &lt; 0 tại ngày hệ thống, kiểm THEO TỪNG KHO; sắp tồn tăng dần rồi sản phẩm, kho.
    /// Tham số: <paramref name="systemDate"/> — ngày hệ thống. Trả về: các vướng (mức Cảnh báo, người thực hiện trống). Tác dụng phụ: ba lần đọc.
    /// </summary>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Các vướng.</returns>
    public async Task<List<StockIntegrityFinding>> NegativeStockAsync(DateTime systemDate, CancellationToken ct)
    {
        var totals = (await _movements.GetStockTotalsAsync(null, systemDate.Date, byWarehouse: true, ct)).Where(x => x.Stock < 0).ToList();
        if (totals.Count == 0)
            return [];
        var productIds = totals.Select(x => x.ProductId).Distinct().ToList();
        var products = (await _products.GetAllAsync(x => productIds.Contains(x.Id) && x.UseWarehouse, ct)).ToDictionary(x => x.Id);
        var warehouseIds = totals.Select(x => x.WarehouseId!.Value).Distinct().ToList();
        var warehouses = (await _warehouses.GetAllAsync(x => warehouseIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        return totals
            .Where(x => products.ContainsKey(x.ProductId))
            .OrderBy(x => x.Stock).ThenBy(x => x.ProductId).ThenBy(x => x.WarehouseId)
            .Select(x =>
            {
                var product = products[x.ProductId];
                var warehouseName = warehouses.TryGetValue(x.WarehouseId!.Value, out var w) ? w.Name : Num(x.WarehouseId.Value);
                return Finding(CheckNegative, IssueNegative, NightAuditIssueLevel.Warning,
                    $"{product.Code} tại {warehouseName} tồn {StockTransferRules.FormatQuantity(x.Stock)}", systemDate.Date, x.ProductId, x.WarehouseId, null, null,
                    InventoryLink(x.ProductId) + "&warehouseId=" + Num(x.WarehouseId.Value));   // gửi Id (không gửi Mã: Mã có dấu cách / Unicode bị FE từ chối — review m5); FE đổi productId ⇒ key = tên sản phẩm
            })
            .ToList();
    }

    /// <summary>
    /// Hàm làm gì: NA-29 (R-12-05-34, 35) — đối chiếu dòng chi tiết của giao dịch có <c>DateSystem</c> = D (kể cả đã huỷ; trừ giao dịch đảo dấu) của sản phẩm theo dõi kho với dòng kho tự sinh:
    /// (a) thiếu dòng kho · (b) lệch số lượng / sản phẩm / kho · (c) dòng kho tự sinh ngày D mà mã dòng chi tiết không còn. Tham số: <paramref name="day"/> — D. Trả về: các vướng (mức Cảnh báo). Tác dụng phụ: ≤ 6 lần đọc dạng tập.
    /// </summary>
    /// <param name="day">Ngày đang đóng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Các vướng.</returns>
    public async Task<List<StockIntegrityFinding>> TransactionMismatchAsync(DateTime day, CancellationToken ct)
    {
        var d = day.Date;
        var transactions = await _transactions.SearchAsync(
            predicate: x => x.DateSystem == d && (x.ReferentType == null || x.ReferentType != StockRules.ReferentCreateCancel),
            select: x => new { x.Id, x.Page, x.ReferentId, x.ReferentType, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct);
        var byId = transactions.ToDictionary(x => x.Id);
        var transactionIds = byId.Keys.ToList();
        var items = transactionIds.Count == 0 ? [] : await _items.GetAllAsync(x => transactionIds.Contains(x.TransactionId) && x.Quantity != 0, ct);
        var productIds = items.Select(x => x.ProductId).Distinct().ToList();
        var tracked = productIds.Count == 0 ? [] : (await _products.GetAllAsync(x => productIds.Contains(x.Id) && x.UseWarehouse, ct)).Select(x => x.Id).ToHashSet();
        items = items.Where(x => tracked.Contains(x.ProductId)).ToList();

        var mainId = (await _warehouses.FirstOrDefaultAsync(x => x.Code == Warehouse.MainWarehouseCode, cancellationToken: ct))?.Id;
        var itemIds = items.Select(x => x.Id).ToList();
        var auto = itemIds.Count == 0 ? [] : await _movements.GetAllAsync(x => x.ReferenceTransactionItemId != null && itemIds.Contains(x.ReferenceTransactionItemId.Value), ct);
        var byRef = auto.GroupBy(x => x.ReferenceTransactionItemId!.Value).ToDictionary(g => g.Key, g => g.ToList());

        // Dòng âm của giao dịch Edit: giao dịch gốc phải có Export cùng sản phẩm thì mới đòi Import (R-12-05-34 (a), R-12-05-35).
        var originIds = items.Where(x => x.Quantity < 0).Select(x => byId[x.TransactionId]).Where(t => t.ReferentType == StockRules.ReferentEdit && t.ReferentId != null)
            .Select(t => t.ReferentId!.Value).Distinct().ToList();
        var exportedOrigin = await ExportedProductsAsync(originIds, ct);

        var result = new List<StockIntegrityFinding>();
        foreach (var item in items.OrderBy(x => x.TransactionId).ThenBy(x => x.Id))
        {
            var tx = byId[item.TransactionId];
            var rows = byRef.GetValueOrDefault(item.Id) ?? [];
            var forward = item.Quantity > 0 ? EStockMovementType.Export : EStockMovementType.Import;
            var original = rows.FirstOrDefault(x => x.Type == forward);
            var expectForward = item.Quantity > 0
                || (tx.ReferentType == StockRules.ReferentEdit && tx.ReferentId is { } origin && exportedOrigin.Contains((origin, item.ProductId)));
            var warehouse = item.WarehouseId ?? mainId;
            if (expectForward && original is null)
                result.Add(Mismatch(item, tx.CreatedUser, tx.CreatedDate, d, $"Dòng chi tiết {Num(item.Id)} của giao dịch {Num(item.TransactionId)} thiếu dòng kho {(forward == EStockMovementType.Export ? "Xuất" : "Nhập")}"));
            else if (original is not null && (original.Quantity != Math.Abs(item.Quantity) || original.ProductId != item.ProductId || original.WarehouseId != warehouse))
                result.Add(Mismatch(item, tx.CreatedUser, tx.CreatedDate, d, $"Dòng kho {Num(original.Id)} lệch dòng chi tiết {Num(item.Id)} (số lượng, sản phẩm hoặc kho)"));

            if (tx.Page == StockRules.CancelledPage && original is not null)
            {
                var counter = rows.FirstOrDefault(x => x.Type != forward);
                if (counter is null)
                    result.Add(Mismatch(item, tx.CreatedUser, tx.CreatedDate, d, $"Giao dịch {Num(item.TransactionId)} đã huỷ nhưng dòng chi tiết {Num(item.Id)} thiếu dòng kho đối ứng"));
                else if (counter.Quantity != original.Quantity || counter.ProductId != original.ProductId || counter.WarehouseId != original.WarehouseId)
                    result.Add(Mismatch(item, tx.CreatedUser, tx.CreatedDate, d, $"Dòng kho đối ứng {Num(counter.Id)} lệch dòng kho gốc {Num(original.Id)}"));
            }
        }

        // (c) Dòng kho tự sinh ngày D mất dòng chi tiết nguồn.
        var orphanCandidates = await _movements.SearchAsync(
            predicate: x => x.Date == d && x.ReferenceTransactionItemId != null,
            select: x => new { x.Id, x.ProductId, x.ReferenceTransactionItemId, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct);
        var refIds = orphanCandidates.Select(x => x.ReferenceTransactionItemId!.Value).Distinct().ToList();
        var known = new HashSet<int>();
        foreach (var chunk in refIds.Chunk(100))   // VW-05 tối đa 100 mã mỗi lần (R-12-05-34)
        {
            var ids = chunk.ToList();
            known.UnionWith((await _items.GetAllAsync(x => ids.Contains(x.Id), ct)).Select(x => x.Id));
        }

        result.AddRange(orphanCandidates.Where(x => !known.Contains(x.ReferenceTransactionItemId!.Value)).Select(x => Finding(CheckMismatch, IssueMismatch, NightAuditIssueLevel.Warning,
            $"Dòng kho {Num(x.Id)} trỏ dòng chi tiết {Num(x.ReferenceTransactionItemId!.Value)} không còn", d, x.ProductId, x.Id, x.CreatedUser, x.CreatedDate, InventoryLink(x.ProductId))));
        return result;
    }

    /// <summary>
    /// Hàm làm gì: GATE-06 (R-12-05-25, 26) — đếm dòng <c>Date</c> ≥ FromDate ở mọi kho, trừ cặp dòng tự sinh (Export gốc + Import đối ứng cùng mã dòng chi tiết) khi CẢ HAI đều ≥ FromDate.
    /// Tham số: <paramref name="fromDate"/>. Trả về: số dòng N. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="fromDate">Ngày bắt đầu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số dòng.</returns>
    public async Task<int> NewDayMovementCountAsync(DateTime fromDate, CancellationToken ct)
    {
        var from = fromDate.Date;
        var rows = await _movements.SearchAsync(
            predicate: x => x.Date >= from,
            select: x => new { x.Type, x.ReferenceTransactionItemId },
            cancellationToken: ct);
        var paired = rows.Where(x => x.ReferenceTransactionItemId != null)
            .GroupBy(x => x.ReferenceTransactionItemId!.Value)
            .Where(g => g.Any(x => x.Type == EStockMovementType.Export) && g.Any(x => x.Type == EStockMovementType.Import))
            .Sum(g => g.Count());
        return rows.Count - paired;
    }

    /// <summary>
    /// Hàm làm gì: chạy bốn kiểm cho tab Kiểm toàn vẹn kho (R-12-05-38) — NA-21 / NA-29 theo <paramref name="day"/>, NA-27 / NA-28 theo trạng thái hiện tại (ngày hệ thống).
    /// Tham số: ngày kiểm, ngày hệ thống, thời điểm Đóng ngày gần nhất, mã kiểm lọc (null = tất cả). Trả về: MỌI vướng (không cắt 200). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="day">Ngày kiểm.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="lastCloseAt">Thời điểm Đóng ngày gần nhất.</param>
    /// <param name="checkCode">Mã kiểm lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Các vướng.</returns>
    public async Task<List<StockIntegrityFinding>> CollectAllAsync(DateTime day, DateTime systemDate, DateTime? lastCloseAt, string? checkCode, CancellationToken ct)
    {
        var result = new List<StockIntegrityFinding>();
        if (checkCode is null or CheckWrongDate)
            result.AddRange(await WrongDateAsync(day, lastCloseAt, ct));
        if (checkCode is null or CheckPendingCount)
            result.AddRange(await PendingCountsAsync(systemDate, ct));
        if (checkCode is null or CheckNegative)
            result.AddRange(await NegativeStockAsync(systemDate, ct));
        if (checkCode is null or CheckMismatch)
            result.AddRange(await TransactionMismatchAsync(day, ct));
        return result;
    }

    /// <summary>Các cặp (giao dịch gốc, sản phẩm) đã sinh dòng Export tự sinh — một lượt đọc dòng chi tiết + một lượt đọc sổ.</summary>
    private async Task<HashSet<(int TransactionId, int ProductId)>> ExportedProductsAsync(List<int> originIds, CancellationToken ct)
    {
        if (originIds.Count == 0)
            return [];
        var originItems = await _items.GetAllAsync(x => originIds.Contains(x.TransactionId) && x.Quantity > 0, ct);
        var ids = originItems.Select(x => x.Id).ToList();
        if (ids.Count == 0)
            return [];
        var exported = (await _movements.GetAllAsync(x => x.Type == EStockMovementType.Export && x.ReferenceTransactionItemId != null && ids.Contains(x.ReferenceTransactionItemId.Value), ct))
            .Select(x => x.ReferenceTransactionItemId!.Value).ToHashSet();
        return originItems.Where(x => exported.Contains(x.Id)).Select(x => (x.TransactionId, x.ProductId)).ToHashSet();
    }

    /// <summary>Dựng vướng NA-29 (<c>KHO_LECH_GIAO_DICH</c>, Cảnh báo) cho một dòng chi tiết: người thực hiện = người ghi giao dịch, lối sửa = M1 lọc sản phẩm (R-12-05-35).</summary>
    private static StockIntegrityFinding Mismatch(TransactionItem item, int actor, DateTime actedAt, DateTime day, string message)
        => Finding(CheckMismatch, IssueMismatch, NightAuditIssueLevel.Warning, message, day, item.ProductId, item.TransactionId, actor, actedAt, InventoryLink(item.ProductId));

    /// <summary>Dựng một vướng đầy đủ (mọi cột của tab Kiểm toàn vẹn kho — R-12-05-39).</summary>
    private static StockIntegrityFinding Finding(string check, string issue, NightAuditIssueLevel level, string message, DateTime? date, int? productId, int? objectId, int? actor, DateTime? actedAt, string? fixLink)
        => new(check, issue, level, message, date, productId, objectId, actor, actedAt, fixLink);

    /// <summary>Lối sửa NA-21: sổ biến động lọc sản phẩm và từ ngày của dòng (R-12-05-31).</summary>
    private static string LedgerLink(int productId, DateTime date)
        => $"/main/stock/movement?productId={Num(productId)}&dateFrom={date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

    /// <summary>Lối sửa NA-29: danh sách tồn lọc theo Id sản phẩm (R-12-05-35).</summary>
    private static string InventoryLink(int productId) => "/main/stock?productId=" + Num(productId);

    /// <summary>Số nguyên dạng bất biến (không dấu nhóm) cho thông điệp / đường dẫn.</summary>
    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Ngày dạng dd/MM/yyyy cho thông điệp.</summary>
    private static string Day(DateTime value) => StockTransferRules.FormatDate(value);
}

using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả đếm tham chiếu DC-12 tới các kho của MỘT lô (R-02-16-11/12/14): mỗi bảng một từ điển «WarehouseId → số» lấy bằng <c>CountByWarehouseAsync</c> — MỘT truy vấn gom cho mỗi bảng, RIÊNG <c>StockTransfer</c> chạy HAI GROUP BY (cột kho nguồn rồi kho đích)
/// nên tổng cộng 6 truy vấn đếm (+ tối đa một truy vấn lấy mã cho mỗi kho có dịch vụ đang dùng khi người gọi xin mã) — rồi gói lại để dịch vụ hỏi tổng / số dịch vụ đang Sử dụng / danh sách theo từng bảng.
/// Sáu bảng: <c>StockReceipt</c> (phiếu nhập, A-238), <c>Service</c> (kèm số đang Sử dụng + mã), <c>TransactionItem</c>, <c>StockMovement</c>, <c>StockCount</c>, <c>StockTransfer</c> (đếm theo HÀNG — một phiếu có kho là nguồn HOẶC đích tính MỘT).
/// Thêm bảng tham chiếu mới (QP-5 chưa chốt nơi giữ danh sách) là thêm MỘT từ điển + MỘT dòng ở <see cref="ToItems"/> / <see cref="Total"/>.
/// </summary>
internal sealed class WarehouseReferenceCounts
{
    /// <summary>Tên bảng hiện trong kết quả đếm — dịch vụ (<c>Service.WarehouseId</c>, kho xuất).</summary>
    public const string TableService = "Service";

    /// <summary>Tên bảng hiện trong kết quả đếm — dòng chi tiết sản phẩm của giao dịch (<c>TransactionItem.WarehouseId</c>).</summary>
    public const string TableTransactionItem = "TransactionItem";

    /// <summary>Tên bảng hiện trong kết quả đếm — sổ biến động kho (<c>StockMovement.WarehouseId</c>).</summary>
    public const string TableStockMovement = "StockMovement";

    /// <summary>Tên bảng hiện trong kết quả đếm — phiếu kiểm kê (<c>StockCount.WarehouseId</c>).</summary>
    public const string TableStockCount = "StockCount";

    /// <summary>Tên bảng hiện trong kết quả đếm — phiếu chuyển kho (<c>StockTransfer.FromWarehouseId</c> / <c>ToWarehouseId</c>).</summary>
    public const string TableStockTransfer = "StockTransfer";

    /// <summary>Tên bảng hiện trong kết quả đếm — phiếu nhập kho (<c>StockReceipt.WarehouseId</c>).</summary>
    public const string TableStockReceipt = "StockReceipt";

    private readonly Dictionary<int, int> _receipts;
    private readonly Dictionary<int, WarehouseServiceUsage> _services;
    private readonly Dictionary<int, int> _transactionItems;
    private readonly Dictionary<int, int> _movements;
    private readonly Dictionary<int, int> _counts;
    private readonly Dictionary<int, int> _transfers;

    /// <summary>
    /// Hàm làm gì: gói sáu kết quả đếm gom nhóm đã lấy từ repository. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="services">Dịch vụ theo kho (tổng, đang Sử dụng, mã).</param>
    /// <param name="transactionItems">Dòng chi tiết giao dịch theo kho.</param>
    /// <param name="movements">Dòng sổ biến động kho theo kho.</param>
    /// <param name="counts">Phiếu kiểm kê theo kho.</param>
    /// <param name="transfers">Phiếu chuyển kho theo kho (theo hàng — nguồn HOẶC đích).</param>
    /// <param name="receipts">Phiếu nhập kho theo kho.</param>
    public WarehouseReferenceCounts(
        Dictionary<int, WarehouseServiceUsage> services,
        Dictionary<int, int> transactionItems,
        Dictionary<int, int> movements,
        Dictionary<int, int> counts,
        Dictionary<int, int> transfers,
        Dictionary<int, int> receipts)
    {
        _receipts = receipts;
        _services = services;
        _transactionItems = transactionItems;
        _movements = movements;
        _counts = counts;
        _transfers = transfers;
    }

    /// <summary>Hàm làm gì: tổng số bản ghi (mọi bảng, mọi trạng thái) đang trỏ tới một kho — nền của chặn xoá IN_USE (R-02-16-14). Trả về: 0 khi không có.</summary>
    /// <param name="warehouseId">Id kho.</param>
    /// <returns>Tổng số bản ghi tham chiếu.</returns>
    public int Total(int warehouseId)
        => Services(warehouseId) + Get(_transactionItems, warehouseId) + Get(_movements, warehouseId) + Get(_counts, warehouseId) + Get(_transfers, warehouseId) + Get(_receipts, warehouseId);

    /// <summary>Hàm làm gì: số dịch vụ ĐANG Sử dụng dùng kho làm kho xuất — nền của chặn Ngừng sử dụng USED_BY_ACTIVE_SERVICE (R-02-16-11b). Trả về: 0 khi không có.</summary>
    /// <param name="warehouseId">Id kho.</param>
    /// <returns>Số dịch vụ đang Sử dụng.</returns>
    public int ActiveServices(int warehouseId) => _services.TryGetValue(warehouseId, out var u) ? u.Active : 0;

    /// <summary>
    /// Hàm làm gì: dựng danh sách «bảng — số bản ghi» của MỘT kho, CHỈ bảng có tổng &gt; 0, theo thứ tự Service · TransactionItem · StockMovement · StockCount · StockTransfer;
    /// <c>ActiveCount</c> + <c>ActiveCodes</c> CHỈ điền ở phần tử <c>Service</c> [AI-PROPOSED — api.yaml CountReferences].
    /// </summary>
    /// <param name="warehouseId">Id kho.</param>
    /// <returns>Các phần tử cho giao diện (rỗng = không còn tham chiếu).</returns>
    public List<WarehouseReferenceCountDTO> ToItems(int warehouseId)
    {
        var items = new List<WarehouseReferenceCountDTO>();
        var total = Services(warehouseId);
        if (total > 0)
        {
            _services.TryGetValue(warehouseId, out var usage);
            items.Add(new WarehouseReferenceCountDTO { TableName = TableService, Count = total, ActiveCount = usage?.Active ?? 0, ActiveCodes = usage?.ActiveCodes.ToList() ?? [] });
        }
        Add(items, TableTransactionItem, Get(_transactionItems, warehouseId));
        Add(items, TableStockMovement, Get(_movements, warehouseId));
        Add(items, TableStockCount, Get(_counts, warehouseId));
        Add(items, TableStockTransfer, Get(_transfers, warehouseId));
        Add(items, TableStockReceipt, Get(_receipts, warehouseId));
        return items;
    }

    /// <summary>Hàm làm gì: tổng số dịch vụ (mọi trạng thái) dùng kho làm kho xuất. Trả về: 0 khi không có.</summary>
    /// <param name="warehouseId">Id kho.</param>
    /// <returns>Tổng số dịch vụ.</returns>
    private int Services(int warehouseId) => _services.TryGetValue(warehouseId, out var u) ? u.Total : 0;

    /// <summary>Hàm làm gì: lấy số đếm của một kho trong một từ điển gom nhóm. Trả về: 0 khi không có.</summary>
    /// <param name="counts">Từ điển «WarehouseId → số».</param>
    /// <param name="warehouseId">Id kho.</param>
    /// <returns>Số đếm.</returns>
    private static int Get(Dictionary<int, int> counts, int warehouseId) => counts.TryGetValue(warehouseId, out var c) ? c : 0;

    /// <summary>Hàm làm gì: thêm một phần tử vào danh sách khi số đếm &gt; 0 (bảng không phải Service nên không có số đang Sử dụng / mã). Trả về: không.</summary>
    /// <param name="items">Danh sách đang dựng.</param>
    /// <param name="table">Tên bảng.</param>
    /// <param name="count">Số bản ghi của bảng.</param>
    private static void Add(List<WarehouseReferenceCountDTO> items, string table, int count)
    {
        if (count > 0)
            items.Add(new WarehouseReferenceCountDTO { TableName = table, Count = count });
    }
}

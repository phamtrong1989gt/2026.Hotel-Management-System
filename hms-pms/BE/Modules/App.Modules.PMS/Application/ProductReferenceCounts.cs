using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Số đếm tham chiếu của một TẬP sản phẩm theo bốn bảng của DC-12 (R-02-11-6 / 19 / 20; A-60: danh sách tham chiếu logic, không khoá ngoại vật lý). Dòng nối <c>ProductsService</c> KHÔNG tính (R-02-11-13).
/// </summary>
internal sealed class ProductReferenceCounts
{
    /// <summary>Tên bảng dòng bán (MOD-08).</summary>
    public const string TableTransactionItem = "TransactionItem";

    /// <summary>Tên bảng sổ biến động kho (MOD-12).</summary>
    public const string TableStockMovement = "StockMovement";

    /// <summary>Tên bảng dòng phiếu kiểm kê (MOD-12).</summary>
    public const string TableStockCountLine = "StockCountLine";

    /// <summary>Tên bảng phiếu chuyển kho (MOD-12).</summary>
    public const string TableStockTransfer = "StockTransfer";

    private readonly IReadOnlyList<(string Table, string Label, Dictionary<int, int> Counts)> _tables;

    /// <summary>
    /// Hàm làm gì: giữ bốn từ điển «ProductId → số dòng». Tham số: mỗi tham số một bảng. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="transactionItems">Đếm ở dòng bán.</param>
    /// <param name="stockMovements">Đếm ở sổ kho.</param>
    /// <param name="stockCountLines">Đếm ở phiếu kiểm kê.</param>
    /// <param name="stockTransfers">Đếm ở phiếu chuyển kho.</param>
    public ProductReferenceCounts(Dictionary<int, int> transactionItems, Dictionary<int, int> stockMovements, Dictionary<int, int> stockCountLines, Dictionary<int, int> stockTransfers)
    {
        _tables =
        [
            (TableTransactionItem, "Giao dịch bán", transactionItems),
            (TableStockMovement, "Biến động kho", stockMovements),
            (TableStockCountLine, "Dòng kiểm kê", stockCountLines),
            (TableStockTransfer, "Phiếu chuyển kho", stockTransfers),
        ];
    }

    /// <summary>Hàm làm gì: tổng số tham chiếu của một sản phẩm. Trả về: tổng (0 khi không có).</summary>
    /// <param name="productId">Id sản phẩm.</param>
    /// <returns>Tổng số tham chiếu.</returns>
    public int Total(int productId) => _tables.Sum(x => x.Counts.GetValueOrDefault(productId));

    /// <summary>Hàm làm gì: danh sách bảng có số &gt; 0 của một sản phẩm (cho giao diện). Trả về: theo thứ tự khai.</summary>
    /// <param name="productId">Id sản phẩm.</param>
    /// <returns>Các dòng đếm.</returns>
    public List<ProductReferenceCountDTO> ToItems(int productId)
        => _tables.Where(x => x.Counts.GetValueOrDefault(productId) > 0)
            .Select(x => new ProductReferenceCountDTO { TableName = x.Table, Count = x.Counts[productId] })
            .ToList();

    /// <summary>Hàm làm gì: chuỗi «nhãn bảng: số» của các bảng có tham chiếu — dùng trong thông điệp UNIT_LOCKED («kèm bảng và số lượng», R-02-11-6). Trả về: chuỗi nối bằng dấu phẩy.</summary>
    /// <param name="productId">Id sản phẩm.</param>
    /// <returns>Chuỗi mô tả.</returns>
    public string Describe(int productId)
        => string.Join(", ", _tables.Where(x => x.Counts.GetValueOrDefault(productId) > 0).Select(x => $"{x.Label}: {x.Counts[productId]}"));
}

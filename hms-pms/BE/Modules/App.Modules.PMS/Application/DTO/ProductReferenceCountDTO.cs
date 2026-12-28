namespace App.Modules.PMS.Application.DTO;

/// <summary>Số bản ghi của MỘT bảng đang tham chiếu một sản phẩm (DC-12 — R-02-11-6 / 19 / 20).</summary>
public class ProductReferenceCountDTO
{
    /// <summary>Tên bảng: <c>TransactionItem</c> · <c>StockMovement</c> · <c>StockCountLine</c> · <c>StockTransfer</c>.</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi.</summary>
    public int Count { get; set; }

    /// <summary>Phần của <see cref="Count"/> thuộc việc ĐANG MỞ: đơn đang mở (dòng bán) hoặc phiếu kiểm kê chưa ghi; 0 khi không có (A-241, cảnh báo khi Ngừng sử dụng).</summary>
    public int OpenCount { get; set; }
}

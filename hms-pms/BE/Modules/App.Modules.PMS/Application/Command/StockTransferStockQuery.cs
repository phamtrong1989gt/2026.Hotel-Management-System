namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số xem tồn của hộp «Chuyển kho» (GET GetStock; R-12-07-23): sản phẩm và hai kho (kho tuỳ chọn — chưa chọn thì tồn của ô đó trống).</summary>
public class StockTransferStockQuery
{
    /// <summary>Sản phẩm đang chọn.</summary>
    public int? ProductId { get; set; }

    /// <summary>Kho nguồn đang chọn.</summary>
    public int? FromWarehouseId { get; set; }

    /// <summary>Kho đích đang chọn.</summary>
    public int? ToWarehouseId { get; set; }
}

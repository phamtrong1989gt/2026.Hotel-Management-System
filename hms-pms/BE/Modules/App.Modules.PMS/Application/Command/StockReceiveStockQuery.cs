namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số dải tồn của hộp Nhập kho (R-12-03-10): sản phẩm (bắt buộc) · kho (tuỳ chọn).</summary>
public class StockReceiveStockQuery
{
    /// <summary>Sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Kho.</summary>
    public int? WarehouseId { get; set; }
}

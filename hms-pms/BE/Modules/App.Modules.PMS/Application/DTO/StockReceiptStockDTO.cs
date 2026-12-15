namespace App.Modules.PMS.Application.DTO;

/// <summary>Tồn của MỘT sản phẩm ở MỘT kho tại ngày hệ thống (hộp lập phiếu nhập kho, cột «Tồn hiện tại» / «Sau nhập»).</summary>
public class StockReceiptStockDTO
{
    /// <summary>Kho.</summary>
    public int WarehouseId { get; set; }

    /// <summary>Tồn (3 chữ số thập phân; có thể âm).</summary>
    public decimal Quantity { get; set; }
}

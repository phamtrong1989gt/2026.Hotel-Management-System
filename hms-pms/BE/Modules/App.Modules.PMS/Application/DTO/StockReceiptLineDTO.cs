namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của phiếu nhập kho ở hộp xem phiếu (F-12-03 R-12-03-30): sản phẩm, đơn vị, số lượng đã nhập và tồn HIỆN TẠI của (kho của phiếu, sản phẩm) — để FE báo trước sản phẩm sẽ ÂM khi huỷ.</summary>
public class StockReceiptLineDTO
{
    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Tên đơn vị tính (VW-10).</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Số lượng đã nhập (3 chữ số thập phân).</summary>
    public decimal Quantity { get; set; }

    /// <summary>Tồn hiện tại của kho của phiếu tại ngày hệ thống (3 chữ số thập phân; có thể âm).</summary>
    public decimal CurrentStock { get; set; }
}

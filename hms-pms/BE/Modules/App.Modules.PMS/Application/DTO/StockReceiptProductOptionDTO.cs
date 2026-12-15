namespace App.Modules.PMS.Application.DTO;

/// <summary>Một sản phẩm của ô tìm sản phẩm ở hộp lập phiếu nhập kho (R-12-03-3): CHỈ sản phẩm <c>UseWarehouse</c> và <c>Status</c> true, kèm đơn vị tính và tồn từng kho đang Sử dụng.</summary>
public class StockReceiptProductOptionDTO
{
    /// <summary>Id sản phẩm.</summary>
    public int Id { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tên đơn vị tính (VW-10).</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Tồn tại ngày hệ thống của các kho đang Sử dụng có dòng sổ khác 0 (kho không có ở đây = tồn 0).</summary>
    public List<StockReceiptStockDTO> Stocks { get; set; } = [];
}

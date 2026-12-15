namespace App.Modules.PMS.Application.DTO;

/// <summary>Một sản phẩm của ô lọc Sản phẩm ở danh sách phiếu nhập kho — mọi sản phẩm có theo dõi kho (<c>UseWarehouse</c>), kể cả đã ngừng (để tra phiếu cũ).</summary>
public class StockReceiptFilterProductDTO
{
    /// <summary>Id sản phẩm.</summary>
    public int Id { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string Name { get; set; } = string.Empty;
}

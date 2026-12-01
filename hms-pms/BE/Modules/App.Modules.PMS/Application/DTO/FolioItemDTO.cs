namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng sản phẩm của giao dịch (<c>TransactionItem</c>; R-08-01-20): số lượng âm ở dòng điều chỉnh / đối trừ.</summary>
public class FolioItemDTO
{
    /// <summary>Id dòng.</summary>
    public int Id { get; set; }

    /// <summary>Id sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Tên sản phẩm lúc bán.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Kho của dòng bán (snapshot).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Giá.</summary>
    public decimal Price { get; set; }

    /// <summary>Thành tiền.</summary>
    public decimal Total { get; set; }

    /// <summary>Số lượng CÒN LẠI của sản phẩm (gốc cộng các dòng điều chỉnh còn hiệu lực cùng sản phẩm) — chỉ có ở dòng của giao dịch GỐC bán theo sản phẩm (A-111 mục 6a); trống ở dòng điều chỉnh / đối trừ.</summary>
    public decimal? RemainingQuantity { get; set; }
}

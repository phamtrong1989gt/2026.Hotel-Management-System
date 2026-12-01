namespace App.Modules.PMS.Application.DTO;

/// <summary>Một sản phẩm của dịch vụ ghi theo từng sản phẩm (R-08-02-14): sản phẩm Sử dụng đã liên kết với dịch vụ (<c>ProductsService</c>).</summary>
public class FolioProductOptionDTO
{
    /// <summary>Id sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Tên sản phẩm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Giá niêm yết.</summary>
    public decimal Price { get; set; }
}

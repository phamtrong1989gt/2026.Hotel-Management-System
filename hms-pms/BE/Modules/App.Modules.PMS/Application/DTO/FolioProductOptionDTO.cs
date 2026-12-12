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

    /// <summary>Tên đơn vị tính của sản phẩm (danh mục <c>Unit</c>); trống = sản phẩm chưa khai đơn vị. Chỉ để xem.</summary>
    public string? UnitName { get; set; }

    /// <summary>Tồn ở kho mà dịch vụ bán từ đó (kho của dịch vụ, trống ⇒ Kho chính) tại ngày hệ thống; trống = sản phẩm không theo dõi kho. Chỉ để xem — máy chủ không chặn bán quá tồn (R-12-05-14).</summary>
    public decimal? Stock { get; set; }
}

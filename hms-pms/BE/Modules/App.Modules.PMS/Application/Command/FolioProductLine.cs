namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng sản phẩm của dịch vụ ghi theo từng sản phẩm (R-08-02-14) hoặc của điều chỉnh một phần theo sản phẩm (R-08-02-28).</summary>
public class FolioProductLine
{
    /// <summary>Id sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Số lượng (dương; điều chỉnh: số lượng trả lại).</summary>
    public decimal Quantity { get; set; }

    /// <summary>BỊ BỎ QUA: giá món luôn là giá niêm yết <c>Product.Price</c> (dev 2026-12-11).</summary>
    public decimal? Price { get; set; }
}

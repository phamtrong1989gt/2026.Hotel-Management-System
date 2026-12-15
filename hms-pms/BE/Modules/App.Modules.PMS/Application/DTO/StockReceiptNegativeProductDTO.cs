namespace App.Modules.PMS.Application.DTO;

/// <summary>Một sản phẩm còn tồn nhỏ hơn 0 SAU lệnh lập / huỷ phiếu (R-12-03-16) — đúng số sản phẩm đã phát EV-13; giao diện nêu để người dùng biết (không chặn).</summary>
public class StockReceiptNegativeProductDTO
{
    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Tồn của kho của phiếu sau lệnh (nhỏ hơn 0).</summary>
    public decimal StockAfter { get; set; }
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dòng sản phẩm thụt vào dưới dòng giao dịch bán theo sản phẩm của Phiếu thanh toán (R-08-07-8).</summary>
public class FolioReceiptItemDTO
{
    /// <summary>Tên sản phẩm lúc bán.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Giá.</summary>
    public decimal Price { get; set; }

    /// <summary>Thành tiền.</summary>
    public decimal Total { get; set; }
}

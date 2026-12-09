namespace App.Modules.PMS.Application.DTO;

/// <summary>Dòng con sản phẩm của giao dịch bán theo sản phẩm (R-15-17-26): tên đã chép, số lượng, đơn giá, thành tiền — KHÔNG cộng vào hàng Tổng.</summary>
public class GuestReportServiceItemDTO
{
    /// <summary>Tên sản phẩm đã chép lúc ghi.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá.</summary>
    public decimal Price { get; set; }

    /// <summary>Thành tiền.</summary>
    public decimal Total { get; set; }
}

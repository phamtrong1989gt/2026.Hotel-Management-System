namespace App.Modules.PMS.Application.DTO;

/// <summary>Dải tồn của hộp Nhập kho (R-12-03-10): tồn hiện tại của (kho, sản phẩm) tại ngày hệ thống + đơn vị + có dòng kho nào chưa (gợi ý tồn đầu kỳ).</summary>
public class StockReceiveStockDTO
{
    /// <summary>Ngày hệ thống (null khi chưa có).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Tên đơn vị tính.</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Tồn hiện tại (null khi chưa có ngày hệ thống hoặc kho không thuộc khách sạn).</summary>
    public decimal? Stock { get; set; }

    /// <summary>Sản phẩm đã có ít nhất một dòng kho ở mọi kho.</summary>
    public bool HasAnyMovement { get; set; }
}

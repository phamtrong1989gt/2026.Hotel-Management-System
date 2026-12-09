using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng danh sách tồn kho M1 (F-12-01 R-12-01-3, 7, 13, 14): sản phẩm (± kho khi xem theo từng kho), tồn tại ngày tra (TÍNH RA, không lưu), hai ngưỡng của SẢN PHẨM, Tình trạng.
/// </summary>
public class StockInventoryDTO
{
    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Sản phẩm đang Sử dụng (nút Nhập kho / Chuyển kho — R-12-01-6).</summary>
    public bool ProductActive { get; set; }

    /// <summary>Cờ theo dõi kho.</summary>
    public bool UseWarehouse { get; set; }

    /// <summary>Tên đơn vị tính (VW-10).</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Kho (chỉ khi xem theo từng kho).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Tên kho.</summary>
    public string? WarehouseName { get; set; }

    /// <summary>Kho đang Sử dụng.</summary>
    public bool? WarehouseActive { get; set; }

    /// <summary>Tồn tại ngày tra.</summary>
    public decimal Stock { get; set; }

    /// <summary>Ngưỡng tối thiểu của sản phẩm.</summary>
    public decimal? MinimumInventory { get; set; }

    /// <summary>Ngưỡng tối đa của sản phẩm.</summary>
    public decimal? MaximumInventory { get; set; }

    /// <summary>Tình trạng.</summary>
    public EStockLevel Level { get; set; }

    /// <summary>Ngày tra đã dùng (null = mọi dòng, khách sạn chưa có ngày hệ thống).</summary>
    public DateTime? AsOfDate { get; set; }
}

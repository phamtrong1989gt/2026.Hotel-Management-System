using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng tồn kho (F-15-09 — R-15-09-10…19); KHÔNG hàng Tổng.</summary>
public class OperationsReportStockRowDTO
{
    /// <summary>Id sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Kho (chỉ khi ô Kho có chọn).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Tên kho.</summary>
    public string? WarehouseName { get; set; }

    /// <summary>Đơn vị tính.</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Tồn đầu kỳ.</summary>
    public decimal Opening { get; set; }

    /// <summary>Nhập.</summary>
    public decimal Import { get; set; }

    /// <summary>Xuất.</summary>
    public decimal Export { get; set; }

    /// <summary>Điều chỉnh (có dấu).</summary>
    public decimal Adjustment { get; set; }

    /// <summary>Tồn cuối kỳ.</summary>
    public decimal Closing { get; set; }

    /// <summary>Tồn tối thiểu của sản phẩm.</summary>
    public decimal? MinimumInventory { get; set; }

    /// <summary>Tồn tối đa của sản phẩm.</summary>
    public decimal? MaximumInventory { get; set; }

    /// <summary>Tình trạng tại Đến ngày.</summary>
    public EStockLevel Level { get; set; }

    /// <summary>Cảnh báo (trống khi Bình thường).</summary>
    public string? LevelLabel { get; set; }

    /// <summary>Có biến động trong kỳ (mở M8).</summary>
    public bool HasMovement { get; set; }
}

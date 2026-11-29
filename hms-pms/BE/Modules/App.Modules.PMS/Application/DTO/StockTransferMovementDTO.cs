using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng sổ kho của phiếu chuyển kho (chỉ xem).</summary>
public class StockTransferMovementDTO
{
    /// <summary>Id dòng sổ kho.</summary>
    public int Id { get; set; }

    /// <summary>Loại dòng: 0 Nhập (Import) · 1 Xuất (Export).</summary>
    public EStockMovementType Type { get; set; }

    /// <summary>Kho của dòng.</summary>
    public int WarehouseId { get; set; }

    /// <summary>Tên kho.</summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>Kho đang Sử dụng.</summary>
    public bool WarehouseActive { get; set; } = true;

    /// <summary>Số lượng lưu ở sổ (số dương).</summary>
    public decimal Quantity { get; set; }

    /// <summary>Thay đổi tồn có dấu (Xuất âm, Nhập dương).</summary>
    public decimal StockChange { get; set; }
}

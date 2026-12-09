namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh màn Kho: ngày hệ thống (VW-01; null khi chưa có) + mọi kho của khách sạn.</summary>
public class StockFormContextDTO
{
    /// <summary>Ngày hệ thống.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Danh sách kho, sắp theo Mã.</summary>
    public List<StockWarehouseOptionDTO> Warehouses { get; set; } = [];
}

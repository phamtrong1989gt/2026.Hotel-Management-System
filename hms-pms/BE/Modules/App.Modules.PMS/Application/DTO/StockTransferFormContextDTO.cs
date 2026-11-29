namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu mở hộp «Chuyển kho» và hàng lọc (GET GetFormContext): ngày hệ thống (VW-01) + danh sách kho của khách sạn.</summary>
public class StockTransferFormContextDTO
{
    /// <summary>Ngày hệ thống của khách sạn; trống khi chưa có dòng <c>TimeSystem</c> (R-12-07-24).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Mọi kho của khách sạn.</summary>
    public List<StockTransferWarehouseOptionDTO> Warehouses { get; set; } = [];
}

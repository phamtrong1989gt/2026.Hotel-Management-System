namespace App.Modules.PMS.Application.DTO;

/// <summary>Danh sách nạp sẵn của các ô lọc chọn ở danh sách phiếu nhập kho (GET GetFilterOptions; R-12-03-29), chỉ của khách sạn đang làm việc.</summary>
public class StockReceiptFilterOptionsDTO
{
    /// <summary>MỌI kho của khách sạn, kể cả đã ngừng.</summary>
    public List<StockReceiptFilterWarehouseDTO> Warehouses { get; set; } = [];

    /// <summary>MỌI sản phẩm có theo dõi kho, kể cả đã ngừng.</summary>
    public List<StockReceiptFilterProductDTO> Products { get; set; } = [];

    /// <summary>Các tài khoản đã lập hoặc huỷ ít nhất một phiếu.</summary>
    public List<StockReceiptFilterUserDTO> Users { get; set; } = [];
}

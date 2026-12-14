namespace App.Modules.PMS.Application.DTO;

/// <summary>Danh sách nạp sẵn của hai ô lọc chọn ở danh sách phiếu chuyển kho (R-12-07-25), chỉ của khách sạn đang làm việc.</summary>
public class StockTransferFilterOptionsDTO
{
    /// <summary>MỌI sản phẩm của khách sạn, kể cả đã ngừng sử dụng hoặc thôi theo dõi kho.</summary>
    public List<StockTransferFilterOptionDTO> Products { get; set; } = [];

    /// <summary>Các tài khoản đã tạo ít nhất một phiếu chuyển kho của khách sạn.</summary>
    public List<StockTransferFilterOptionDTO> Creators { get; set; } = [];
}

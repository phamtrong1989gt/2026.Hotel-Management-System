namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Dữ liệu mở hộp lập phiếu nhập kho (GET GetFormContext; R-12-03-3 / 4 / 10 / 11): ngày hệ thống + kho đang Sử dụng + sản phẩm đạt kèm tồn từng kho — MỘT lần gọi cho cả hộp (FE lọc cục bộ khi gõ, UI-12-03-3).
/// </summary>
public class StockReceiptFormContextDTO
{
    /// <summary>Ngày hệ thống (VW-01); trống khi chưa có dòng <c>TimeSystem</c> ⇒ khoá Lưu (R-12-03-11).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Kho đang Sử dụng, sắp theo Mã.</summary>
    public List<StockReceiptWarehouseOptionDTO> Warehouses { get; set; } = [];

    /// <summary>Sản phẩm theo dõi kho đang Sử dụng, sắp theo Mã.</summary>
    public List<StockReceiptProductOptionDTO> Products { get; set; } = [];
}

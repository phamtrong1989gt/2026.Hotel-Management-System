namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu hộp xem phiếu (GET GetById): mọi cột của <see cref="StockTransferDTO"/> + đơn vị tính. Hai dòng sổ kho của phiếu đọc bằng đường riêng GET GetMovements (R88: GetById không mang danh sách bản ghi con).</summary>
public class StockTransferDetailDTO : StockTransferDTO
{
    /// <summary>Tên đơn vị tính của sản phẩm.</summary>
    public string UnitName { get; set; } = string.Empty;
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một kho của ô lọc Kho ở danh sách phiếu nhập kho — gồm cả kho đã Ngừng sử dụng (để tra phiếu cũ).</summary>
public class StockReceiptFilterWarehouseDTO
{
    /// <summary>Id kho.</summary>
    public int Id { get; set; }

    /// <summary>Tên kho.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Kho đang Sử dụng (false ⇒ giao diện thêm «(đã ngừng)»).</summary>
    public bool Active { get; set; }
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một kho của ô chọn Kho ở hộp lập phiếu nhập kho — CHỈ kho đang Sử dụng (R-12-03-4).</summary>
public class StockReceiptWarehouseOptionDTO
{
    /// <summary>Id kho.</summary>
    public int Id { get; set; }

    /// <summary>Mã kho.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên kho.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Kho chính (Mã <c>KHO_CHINH</c>) — điền sẵn.</summary>
    public bool IsMain { get; set; }
}

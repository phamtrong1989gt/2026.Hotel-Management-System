namespace App.Modules.PMS.Application.DTO;

/// <summary>Một kho của ô chọn ở màn Chuyển kho — gồm cả kho đã Ngừng sử dụng (kho nguồn và ô lọc dùng được; kho đích thì không — R-12-07-5 / 6 / 25).</summary>
public class StockTransferWarehouseOptionDTO
{
    /// <summary>Id kho.</summary>
    public int Id { get; set; }

    /// <summary>Mã kho.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên kho.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Kho đang Sử dụng.</summary>
    public bool IsActive { get; set; }

    /// <summary>Kho chính (Mã <c>KHO_CHINH</c>) — điền sẵn làm kho nguồn.</summary>
    public bool IsMain { get; set; }
}

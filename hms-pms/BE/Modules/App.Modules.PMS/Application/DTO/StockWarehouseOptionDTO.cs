namespace App.Modules.PMS.Application.DTO;

/// <summary>Một kho của ô chọn / ô lọc (gồm cả kho đã Ngừng sử dụng — R-12-01-10).</summary>
public class StockWarehouseOptionDTO
{
    /// <summary>Id kho.</summary>
    public int Id { get; set; }

    /// <summary>Mã kho.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên kho.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang Sử dụng.</summary>
    public bool IsActive { get; set; }

    /// <summary>Là Kho chính (<c>KHO_CHINH</c>).</summary>
    public bool IsMain { get; set; }
}

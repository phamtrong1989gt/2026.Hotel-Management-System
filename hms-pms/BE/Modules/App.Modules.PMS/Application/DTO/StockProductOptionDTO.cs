namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục ô chọn / ô lọc sản phẩm của module Kho.</summary>
public class StockProductOptionDTO
{
    /// <summary>Id sản phẩm.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn «Mã · Tên» (kèm tình trạng khi đã ngừng / không theo dõi kho).</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Tên đơn vị tính.</summary>
    public string UnitName { get; set; } = string.Empty;
}

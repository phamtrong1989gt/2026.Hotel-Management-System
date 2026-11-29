namespace App.Modules.PMS.Application.DTO;

/// <summary>Một sản phẩm của ô chọn ở màn Chuyển kho (chỉ sản phẩm theo dõi kho và đang Sử dụng — R-12-07-4).</summary>
public class StockTransferProductOptionDTO
{
    /// <summary>Id sản phẩm.</summary>
    public int Id { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Chữ hiện ở ô chọn: «Mã · Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Tên đơn vị tính (hậu tố ô Số lượng).</summary>
    public string UnitName { get; set; } = string.Empty;
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tồn của một sản phẩm ở hai kho tại ngày hệ thống (R-12-07-23, LF-M12-02) — tính ra từ sổ, không lưu.</summary>
public class StockTransferStockDTO
{
    /// <summary>Ngày hệ thống dùng để tính; trống khi khách sạn chưa có ngày hệ thống.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Tên đơn vị tính của sản phẩm.</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Tồn ở kho nguồn; trống khi chưa chọn kho nguồn hoặc chưa có ngày hệ thống.</summary>
    public decimal? FromStock { get; set; }

    /// <summary>Tồn ở kho đích; trống khi chưa chọn kho đích hoặc chưa có ngày hệ thống.</summary>
    public decimal? ToStock { get; set; }
}

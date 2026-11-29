namespace App.Modules.PMS.Application.DTO;

/// <summary>Đầu trang cấu hình hoá đơn điện tử (R-09-04-20, -22, -42).</summary>
public class EInvoiceProviderOverviewDTO
{
    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Số dòng cấu hình.</summary>
    public int ConfigCount { get; set; }

    /// <summary>Có cấu hình đang hiệu lực.</summary>
    public bool HasEffectiveConfig { get; set; }

    /// <summary>Id cấu hình hiệu lực.</summary>
    public int? EffectiveConfigId { get; set; }

    /// <summary>Nhà cung cấp hiệu lực.</summary>
    public string? EffectiveProviderCode { get; set; }

    /// <summary>Cấu hình hiệu lực ở chế độ Thử (nhãn trống tính là Thử) — hiện dải đỏ.</summary>
    public bool IsTestEnvironment { get; set; }
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dịch vụ đủ điều kiện gán (SearchEligibleServices, R-02-12-10) — kèm giá / thuế / phí / IsNET để xem trước ở hộp Gán (R-02-12-13).</summary>
public class HotelServiceBindingServiceOptionDTO
{
    /// <summary>Id dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Tên loại dịch vụ.</summary>
    public string ServiceTypeName { get; set; } = string.Empty;

    /// <summary>Giá niêm yết.</summary>
    public decimal Price { get; set; }

    /// <summary>Thuế suất (%).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Phí dịch vụ (%).</summary>
    public decimal ServiceCharge { get; set; }

    /// <summary>Giá đã gồm thuế phí.</summary>
    public bool IsNET { get; set; }
}

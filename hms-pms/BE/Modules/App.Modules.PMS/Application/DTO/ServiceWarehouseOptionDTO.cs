namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục ô chọn kho xuất (SearchWarehouses) — chỉ kho đang Sử dụng của khách sạn (R-02-10-30).</summary>
public class ServiceWarehouseOptionDTO
{
    /// <summary>Id kho.</summary>
    public int Id { get; set; }

    /// <summary>Mã kho.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên kho.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng tổng theo loại dịch vụ (R-08-01-13) hoặc dòng tiêu đề nhóm của bảng giao dịch (R-08-01-11): tên loại, số giao dịch, tổng <c>Total</c>.</summary>
public class FolioServiceTypeTotalDTO
{
    /// <summary>Id loại dịch vụ (0 = không xác định).</summary>
    public int ServiceTypeId { get; set; }

    /// <summary>Tên loại dịch vụ.</summary>
    public string ServiceTypeName { get; set; } = string.Empty;

    /// <summary>Số giao dịch.</summary>
    public int Count { get; set; }

    /// <summary>Tổng <c>Total</c> có dấu.</summary>
    public decimal Total { get; set; }
}

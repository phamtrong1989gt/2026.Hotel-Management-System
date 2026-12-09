namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng Top 5 dịch vụ (R-15-07-19) — cột Số lượng ẨN (decisions #13).</summary>
public class OperationsReportTopServiceDTO
{
    /// <summary>Id dịch vụ.</summary>
    public int ServiceId { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Σ Total.</summary>
    public decimal Total { get; set; }
}

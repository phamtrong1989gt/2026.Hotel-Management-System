namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mã định danh của nhà cung cấp (<c>EInvoiceProviderRef</c>, chỉ ghi thêm — F-09-06 R-09-06-17).</summary>
public class EInvoiceProviderRefDTO
{
    /// <summary>Tên mã.</summary>
    public string RefKey { get; set; } = string.Empty;

    /// <summary>Giá trị.</summary>
    public string RefValue { get; set; } = string.Empty;

    /// <summary>Thời điểm ghi.</summary>
    public DateTime CreatedDate { get; set; }
}

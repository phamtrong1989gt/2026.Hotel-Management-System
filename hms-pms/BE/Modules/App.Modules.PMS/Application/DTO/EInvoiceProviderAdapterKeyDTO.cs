namespace App.Modules.PMS.Application.DTO;

/// <summary>Khai báo một khoá riêng của bộ chuyển đổi.</summary>
public class EInvoiceProviderAdapterKeyDTO
{
    /// <summary>Tên khoá.</summary>
    public string KeyName { get; set; } = string.Empty;

    /// <summary>Bắt buộc.</summary>
    public bool IsRequired { get; set; }

    /// <summary>Kiểu (<c>text</c>).</summary>
    public string DataType { get; set; } = string.Empty;

    /// <summary>Giá trị mặc định của nhà cung cấp.</summary>
    public string? DefaultValue { get; set; }
}

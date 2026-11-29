using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Bản khai báo một bộ chuyển đổi đã cài (R-09-04-8, -26) — chỉ đọc.</summary>
public class EInvoiceProviderAdapterDTO
{
    /// <summary>Mã nhà cung cấp.</summary>
    public string ProviderCode { get; set; } = string.Empty;

    /// <summary>Bắt buộc tên đăng nhập.</summary>
    public bool RequiresUsername { get; set; }

    /// <summary>Bắt buộc khoá bí mật.</summary>
    public bool RequiresSecret { get; set; }

    /// <summary>Có lệnh kiểm tra kết nối (nút làm ở đợt sau).</summary>
    public bool SupportsConnectionTest { get; set; }

    /// <summary>Loại thuế suất gửi được.</summary>
    public List<ETaxRateType> TaxRateTypes { get; set; } = [];

    /// <summary>Khoá riêng.</summary>
    public List<EInvoiceProviderAdapterKeyDTO> Keys { get; set; } = [];

    /// <summary>Bảng khả năng.</summary>
    public List<EInvoiceProviderCapabilityDTO> Capabilities { get; set; } = [];
}

using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng cấu hình nhà cung cấp (R-09-04-39, -40). [Security] KHÔNG mang khoá: chỉ cờ <see cref="HasApiSecret"/> (R-09-04-38).
/// </summary>
public class EInvoiceProviderConfigDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Mã nhà cung cấp.</summary>
    public string ProviderCode { get; set; } = string.Empty;

    /// <summary>Mẫu số.</summary>
    public string TemplateNo { get; set; } = string.Empty;

    /// <summary>Ký hiệu.</summary>
    public string SeriesSymbol { get; set; } = string.Empty;

    /// <summary>Địa chỉ kết nối.</summary>
    public string ApiEndpoint { get; set; } = string.Empty;

    /// <summary>Tên đăng nhập.</summary>
    public string? ApiUsername { get; set; }

    /// <summary>Đã đặt khoá bí mật.</summary>
    public bool HasApiSecret { get; set; }

    /// <summary>Nhãn môi trường.</summary>
    public EInvoiceEnvironment? EnvironmentLabel { get; set; }

    /// <summary>Đang hoạt động.</summary>
    public bool IsActive { get; set; }

    /// <summary>Đang hiệu lực tại giờ Việt Nam hiện tại (R-09-04-11).</summary>
    public bool IsEffective { get; set; }

    /// <summary>Hiệu lực từ.</summary>
    public DateTime EffectiveFrom { get; set; }

    /// <summary>Hiệu lực đến.</summary>
    public DateTime? EffectiveTo { get; set; }

    /// <summary>Số hoá đơn dùng cấu hình (R-09-04-39).</summary>
    public int UsedCount { get; set; }

    /// <summary>Còn bộ chuyển đổi cho mã này (R-09-04-23).</summary>
    public bool HasAdapter { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }
}

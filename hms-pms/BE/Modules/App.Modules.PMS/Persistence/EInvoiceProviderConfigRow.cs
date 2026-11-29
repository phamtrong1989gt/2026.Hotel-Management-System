using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Chiếu ĐỌC của một dòng cấu hình nhà cung cấp — KHÔNG mang khoá: chỉ cờ <see cref="HasApiSecret"/> (<c>ApiSecretEnc IS NOT NULL</c>), nên đọc danh sách / hộp sửa KHÔNG giải mã gì (R-09-04-38).
/// </summary>
public sealed class EInvoiceProviderConfigRow
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; init; }

    /// <summary>Mã nhà cung cấp.</summary>
    public string ProviderCode { get; init; } = string.Empty;

    /// <summary>Mẫu số.</summary>
    public string TemplateNo { get; init; } = string.Empty;

    /// <summary>Ký hiệu.</summary>
    public string SeriesSymbol { get; init; } = string.Empty;

    /// <summary>Địa chỉ kết nối.</summary>
    public string ApiEndpoint { get; init; } = string.Empty;

    /// <summary>Tên đăng nhập.</summary>
    public string? ApiUsername { get; init; }

    /// <summary>Đã đặt khoá bí mật.</summary>
    public bool HasApiSecret { get; init; }

    /// <summary>Đang hoạt động.</summary>
    public bool IsActive { get; init; }

    /// <summary>Hiệu lực từ.</summary>
    public DateTime EffectiveFrom { get; init; }

    /// <summary>Hiệu lực đến.</summary>
    public DateTime? EffectiveTo { get; init; }

    /// <summary>Nhãn môi trường.</summary>
    public EInvoiceEnvironment? EnvironmentLabel { get; init; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; init; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; init; }
}

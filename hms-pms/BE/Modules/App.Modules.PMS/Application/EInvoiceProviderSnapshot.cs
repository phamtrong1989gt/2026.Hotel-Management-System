using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Ảnh chụp chín cột KHÔNG bí mật của một cấu hình — nền so «cũ → mới» của nhật ký (R-09-04-36).</summary>
/// <param name="ProviderCode">Mã nhà cung cấp.</param>
/// <param name="TemplateNo">Mẫu số.</param>
/// <param name="SeriesSymbol">Ký hiệu.</param>
/// <param name="ApiEndpoint">Địa chỉ.</param>
/// <param name="ApiUsername">Tên đăng nhập.</param>
/// <param name="EnvironmentLabel">Nhãn môi trường.</param>
/// <param name="IsActive">Đang hoạt động.</param>
/// <param name="EffectiveFrom">Hiệu lực từ.</param>
/// <param name="EffectiveTo">Hiệu lực đến.</param>
public sealed record EInvoiceProviderSnapshot(
    string ProviderCode, string TemplateNo, string SeriesSymbol, string ApiEndpoint, string? ApiUsername, EInvoiceEnvironment? EnvironmentLabel, bool IsActive, DateTime EffectiveFrom, DateTime? EffectiveTo)
{
    /// <summary>Chụp từ thực thể (không đụng khoá).</summary>
    /// <param name="config">Cấu hình.</param>
    /// <returns>Ảnh chụp.</returns>
    public static EInvoiceProviderSnapshot From(EInvoiceProviderConfig config) => new(
        config.ProviderCode, config.TemplateNo, config.SeriesSymbol, config.ApiEndpoint, config.ApiUsername, config.EnvironmentLabel, config.IsActive, config.EffectiveFrom, config.EffectiveTo);
}

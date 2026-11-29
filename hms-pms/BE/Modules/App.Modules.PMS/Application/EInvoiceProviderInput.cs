using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Phần KHÔNG bí mật của lệnh Thêm / Sửa cấu hình sau khi kiểm bắt buộc và độ dài: chữ đã cắt, mốc giờ Việt Nam.</summary>
/// <param name="ProviderCode">Mã nhà cung cấp.</param>
/// <param name="TemplateNo">Mẫu số.</param>
/// <param name="SeriesSymbol">Ký hiệu.</param>
/// <param name="ApiEndpoint">Địa chỉ.</param>
/// <param name="ApiUsername">Tên đăng nhập (null = trống).</param>
/// <param name="Environment">Nhãn môi trường.</param>
/// <param name="EffectiveFrom">Hiệu lực từ.</param>
public sealed record EInvoiceProviderInput(
    string ProviderCode, string TemplateNo, string SeriesSymbol, string ApiEndpoint, string? ApiUsername, EInvoiceEnvironment Environment, DateTime EffectiveFrom);

using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cấu hình nhà cung cấp truyền cho bộ chuyển đổi (cấu hình mà hoá đơn đã chụp lúc ký, hoặc cấu hình hiệu lực khi xem trước — R-09-02-11, R-09-01-47).
/// </summary>
/// <remarks>[Security] <see cref="ApiSecret"/> và <see cref="Keys"/> đã giải mã ở máy chủ — KHÔNG ghi vào nhật ký lõi / thông điệp lỗi / ResultJson; lớp không ghi đè <c>ToString</c> ngoài bản tự sinh của record (không dùng để in).</remarks>
/// <param name="ProviderConfigId">Mã cấu hình.</param>
/// <param name="ProviderCode">Mã nhà cung cấp.</param>
/// <param name="TemplateNo">Mẫu số.</param>
/// <param name="SeriesSymbol">Ký hiệu.</param>
/// <param name="ApiEndpoint">Địa chỉ kết nối.</param>
/// <param name="ApiUsername">Tên đăng nhập.</param>
/// <param name="ApiSecret">Khoá bí mật đã giải mã.</param>
/// <param name="Environment">Nhãn môi trường (null = Thử).</param>
/// <param name="Keys">Khoá riêng đã giải mã.</param>
public sealed record EInvoiceAdapterContext(
    int ProviderConfigId,
    string ProviderCode,
    string TemplateNo,
    string SeriesSymbol,
    string ApiEndpoint,
    string? ApiUsername,
    string? ApiSecret,
    EInvoiceEnvironment? Environment,
    IReadOnlyDictionary<string, string?> Keys)
{
    /// <summary>Cấu hình nhãn Thử (trống được coi là Thử — EInvoiceEnvironment).</summary>
    public bool IsTest => Environment != EInvoiceEnvironment.That;
}

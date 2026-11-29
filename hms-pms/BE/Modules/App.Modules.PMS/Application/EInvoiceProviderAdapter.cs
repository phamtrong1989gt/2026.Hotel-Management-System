using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản KHAI BÁO tĩnh của một bộ chuyển đổi nhà cung cấp hoá đơn (EP-02, DC-21): khoá cấu hình và bảng khả năng. Đợt 1 KHÔNG có mã gọi nhà cung cấp qua mạng (D87, R-09-04-5).
/// </summary>
/// <param name="ProviderCode">Mã nhà cung cấp.</param>
/// <param name="RequiresUsername">Bắt buộc <c>ApiUsername</c> theo kiểu xác thực (R-09-04-6).</param>
/// <param name="RequiresSecret">Bắt buộc <c>ApiSecret</c> (R-09-04-6).</param>
/// <param name="SupportsConnectionTest">Khai có lệnh kiểm tra kết nối (R-09-04-24; nút chưa sinh ở đợt 1).</param>
/// <param name="TaxRateTypes">Loại thuế suất gửi được (R-09-05-18, dùng ở bước Ký đợt sau).</param>
/// <param name="Keys">Khoá riêng của bộ (ngoài địa chỉ, tên đăng nhập, khoá bí mật).</param>
/// <param name="Capabilities">Bảng khả năng.</param>
public sealed record EInvoiceProviderAdapter(
    string ProviderCode,
    bool RequiresUsername,
    bool RequiresSecret,
    bool SupportsConnectionTest,
    IReadOnlyList<ETaxRateType> TaxRateTypes,
    IReadOnlyList<EInvoiceProviderKeyDeclaration> Keys,
    IReadOnlyList<EInvoiceProviderCapability> Capabilities);

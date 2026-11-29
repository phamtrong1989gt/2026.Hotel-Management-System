namespace App.Modules.PMS.Application;

/// <summary>Trạng thái đang lưu mà <see cref="EInvoiceProviderKeyPlanner"/> cần để tính kế hoạch (không chứa giá trị khoá).</summary>
/// <param name="Adapter">Bộ chuyển đổi của mã nhà cung cấp MỚI; <c>null</c> khi bộ đã bị gỡ (R-09-04-23).</param>
/// <param name="ProviderCode">Mã nhà cung cấp mới (cho câu lỗi).</param>
/// <param name="ProviderChanged">Đổi nhà cung cấp ở lệnh Sửa — giá trị cũ không còn tính (R-09-04-9).</param>
/// <param name="HadUsername">Dòng đang lưu có <c>ApiUsername</c>.</param>
/// <param name="HadSecret">Dòng đang lưu có <c>ApiSecret</c>.</param>
/// <param name="StoredKeys">Khoá riêng đang lưu: tên → đã đặt giá trị.</param>
public sealed record EInvoiceProviderKeyPlanContext(
    EInvoiceProviderAdapter? Adapter,
    string ProviderCode,
    bool ProviderChanged,
    bool HadUsername,
    bool HadSecret,
    IReadOnlyDictionary<string, bool> StoredKeys);

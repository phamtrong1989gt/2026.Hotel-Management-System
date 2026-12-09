using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Ảnh chụp hoá đơn đưa cho bộ chuyển đổi (R-09-02-30): dựng từ các bảng <c>EInvoice*</c>; bộ chuyển đổi KHÔNG đọc bảng nghiệp vụ nào khác và KHÔNG tính lại tiền (R-09-02-31).
/// </summary>
/// <param name="Invoice">Hoá đơn (bản đọc, không theo dõi).</param>
/// <param name="Items">Dòng.</param>
/// <param name="TaxSummaries">Tổng hợp thuế.</param>
/// <param name="Original">Hoá đơn gốc (điều chỉnh / thay thế / huỷ — R-09-03-6) hoặc null.</param>
/// <param name="ProviderRefs">Mã tham chiếu đã ghi (<c>EInvoiceProviderRef</c>).</param>
/// <param name="SendBuyerId">Gửi số giấy tờ người mua (<c>EInvoiceSetting.SendBuyerIdToProvider</c> — R-09-01-24).</param>
public sealed record EInvoiceDocument(
    EInvoice Invoice,
    IReadOnlyList<EInvoiceItem> Items,
    IReadOnlyList<EInvoiceTaxSummary> TaxSummaries,
    EInvoice? Original,
    IReadOnlyDictionary<string, string> ProviderRefs,
    bool SendBuyerId);

using System.Globalization;
using System.Text;
using System.Text.Json;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ chuyển đổi GIẢ LẬP (DEV CHỐT 2): mã nhà cung cấp riêng <see cref="Code"/>, KHÔNG gọi mạng, chạy thử trọn luồng ký → phát hành → tra cứu → huỷ / điều chỉnh / thay thế → xem trước.
/// CHỈ chạy với cấu hình nhãn Thử (<see cref="EInvoiceAdapterCapabilities.TestEnvironmentOnly"/>; dịch vụ chặn trước khi gọi). Kết quả tất định theo hoá đơn:
/// số hoá đơn = mã hoá đơn 7 chữ số, mã chính = <c>IssueRequestId</c>; tra cứu trả «Đã phát hành» khi hoá đơn đã có mã chính, ngược lại «Chưa có» (không giữ trạng thái riêng).
/// Payload chỉ chứa mã / số tiền — KHÔNG khoá, KHÔNG dữ liệu cá nhân người mua.
/// </summary>
public sealed class EInvoiceSimulatorAdapter : IEInvoiceAdapter
{
    /// <summary>Mã nhà cung cấp của bộ giả lập.</summary>
    public const string Code = EInvoiceProviderAdapters.Simulator;

    private static readonly byte[] PreviewPdf = Encoding.ASCII.GetBytes(
        "%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF\n");

    /// <inheritdoc />
    public string ProviderCode => Code;

    /// <inheritdoc />
    public EInvoiceAdapterCapabilities Capabilities { get; } = new()
    {
        IssueMode = EInvoiceIssueMode.OneStep,
        SupportsQuery = true,
        SupportsCancel = true,
        SupportsAdjust = true,
        SupportsReplace = true,
        MaxTaxRatesPerInvoice = null,
        TaxRateTypes = Enum.GetValues<ETaxRateType>(),
        SupportsDiscountLine = true,
        RequiresItemCode = false,
        MaxLines = null,
        ProviderSendsEmail = false,
        ReturnsTaxAuthorityCode = true,
        SellerByAccount = false,
        DedupWindow = null,
        SupportsPreviewDraft = true,
        RequiresAgreementDocument = false,
        RequiresUsername = false,
        RequiresSecret = false,
        RequiredKeys = [],
        TestEnvironmentOnly = true,
    };

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> CreateDraftAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
    {
        var refs = new Dictionary<string, string> { ["SimDraftId"] = $"SIM-{document.Invoice.Id.ToString(CultureInfo.InvariantCulture)}" };
        return Task.FromResult(new EInvoiceAdapterResult
        {
            Outcome = EInvoiceAdapterOutcome.Success, NewRefs = refs,
            RequestPayload = Payload("create", document), ResponsePayload = Json(new { ok = true, refs }),
        });
    }

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> SignAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
        => Task.FromResult(Issued("sign", document));

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> AdjustAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
        => Task.FromResult(Issued("adjust", document));

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> ReplaceAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
        => Task.FromResult(Issued("replace", document));

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> CancelAsync(EInvoiceAdapterContext context, EInvoiceDocument document, string reason, CancellationToken ct)
        => Task.FromResult(new EInvoiceAdapterResult
        {
            Outcome = EInvoiceAdapterOutcome.Success,
            RequestPayload = Payload("cancel", document), ResponsePayload = Json(new { ok = true, cancelled = document.Invoice.ProviderInvoiceId }),
        });

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> QueryAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
    {
        var invoice = document.Invoice;
        var state = invoice.Status == EInvoiceStatus.Cancelled ? EInvoiceQueryState.Cancelled
            : string.IsNullOrEmpty(invoice.ProviderInvoiceId) ? EInvoiceQueryState.NotFound : EInvoiceQueryState.Issued;
        return Task.FromResult(new EInvoiceAdapterResult
        {
            Outcome = EInvoiceAdapterOutcome.Success, QueryState = state,
            InvoiceNumber = invoice.InvoiceNumber, LookupCode = invoice.LookupCode, TaxAuthorityCode = invoice.TaxAuthorityCode, ProviderInvoiceId = invoice.ProviderInvoiceId, IssuedAt = invoice.IssuedAt,
            RequestPayload = Payload("query", document), ResponsePayload = Json(new { ok = true, state = state.ToString() }),
        });
    }

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> PreviewDraftAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
        => Task.FromResult(new EInvoiceAdapterResult { Outcome = EInvoiceAdapterOutcome.Success, File = PreviewPdf.ToArray() });

    /// <summary>Kết quả phát hành giả lập thành công.</summary>
    private static EInvoiceAdapterResult Issued(string operation, EInvoiceDocument document)
    {
        var invoice = document.Invoice;
        var requestId = invoice.IssueRequestId ?? Guid.NewGuid().ToString("N").ToUpperInvariant();
        var number = invoice.Id.ToString("D7", CultureInfo.InvariantCulture);
        var issuedAt = AppClock.Now;
        issuedAt = new DateTime(issuedAt.Year, issuedAt.Month, issuedAt.Day, issuedAt.Hour, issuedAt.Minute, issuedAt.Second, issuedAt.Kind);
        var lookupCode = $"SIM{requestId[..Math.Min(12, requestId.Length)]}";
        return new EInvoiceAdapterResult
        {
            Outcome = EInvoiceAdapterOutcome.Success,
            InvoiceNumber = number,
            LookupCode = lookupCode,
            TaxAuthorityCode = invoice.HasTaxAuthorityCode ? $"SIMCQT{number}" : null,
            ProviderInvoiceId = requestId,
            IssuedAt = issuedAt,
            RequestPayload = Payload(operation, document),
            ResponsePayload = Json(new { ok = true, invoiceNumber = number, lookupCode, providerInvoiceId = requestId }),
        };
    }

    /// <summary>Nội dung giả lập gửi nhà cung cấp (không chứa bí mật).</summary>
    private static string Payload(string operation, EInvoiceDocument document)
        => Json(new
        {
            simulator = true,
            operation,
            invoiceId = document.Invoice.Id,
            issueRequestId = document.Invoice.IssueRequestId,
            lines = document.Items.Count,
            totalAmount = document.Invoice.TotalAmount,
            buyerKind = document.Invoice.BuyerKind,   // #38: kiểu người mua (NĐ 254/2026) — không mang dữ liệu cá nhân
            originalId = document.Original?.Id,
        });

    /// <summary>Tuần tự hoá đối tượng sang JSON.</summary>
    private static string Json(object value) => JsonSerializer.Serialize(value);
}

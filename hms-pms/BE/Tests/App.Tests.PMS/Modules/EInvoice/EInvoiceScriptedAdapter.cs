using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Bộ chuyển đổi nhà cung cấp GIẢ điều khiển được cho test luồng phát hành: đếm số lần Ký / Tra cứu, ghi lại mã yêu cầu và token nhận được, kết quả do test đặt.
/// Không gọi mạng. Mã nhà cung cấp riêng <see cref="Code"/> (cấu hình gieo trong test trỏ tới mã này).
/// </summary>
public sealed class EInvoiceScriptedAdapter : IEInvoiceAdapter
{
    /// <summary>Mã nhà cung cấp của bộ giả.</summary>
    public const string Code = "TEST_SCRIPTED";

    /// <inheritdoc />
    public string ProviderCode => Code;

    /// <inheritdoc />
    public EInvoiceAdapterCapabilities Capabilities { get; set; } = new()
    {
        IssueMode = EInvoiceIssueMode.OneStep, SupportsQuery = true, SupportsCancel = true, SupportsAdjust = true, SupportsReplace = true,
        TaxRateTypes = Enum.GetValues<ETaxRateType>(), SupportsDiscountLine = true, ReturnsTaxAuthorityCode = false, DedupWindow = null,
    };

    /// <summary>Trạng thái mà lệnh Tra cứu trả về (mặc định «Chưa có»).</summary>
    public EInvoiceQueryState QueryState { get; set; } = EInvoiceQueryState.NotFound;

    /// <summary>Kết quả của lệnh Ký: Thành công (mặc định), Từ chối rõ, hoặc Chưa rõ kết quả.</summary>
    public EInvoiceAdapterOutcome SignOutcome { get; set; } = EInvoiceAdapterOutcome.Success;

    /// <summary>Việc chạy NGAY TRƯỚC khi lệnh Tra cứu trả kết quả (vd huỷ token của request giữa lúc đang tra cứu).</summary>
    public Action? BeforeQueryReturns { get; set; }

    /// <summary>Việc chạy NGAY TRƯỚC khi lệnh Ký trả kết quả (vd huỷ token của request để giả lập người dùng đóng tab giữa cuộc gọi).</summary>
    public Action? BeforeSignReturns { get; set; }

    /// <summary>Số lần lệnh Ký được gọi (= số lần hoá đơn được GỬI tới nhà cung cấp).</summary>
    public int SignCalls { get; private set; }

    /// <summary>Số lần lệnh Tra cứu được gọi.</summary>
    public int QueryCalls { get; private set; }

    /// <summary>Mã yêu cầu (<c>IssueRequestId</c>) của từng lần Ký, theo thứ tự.</summary>
    public List<string?> SignedRequestIds { get; } = [];

    /// <summary>Token mà lần Ký gần nhất nhận được.</summary>
    public CancellationToken LastSignToken { get; private set; }

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> SignAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
    {
        SignCalls++;
        SignedRequestIds.Add(document.Invoice.IssueRequestId);
        LastSignToken = ct;
        BeforeSignReturns?.Invoke();
        return Task.FromResult(SignOutcome switch
        {
            EInvoiceAdapterOutcome.Success => Issued(document),
            EInvoiceAdapterOutcome.Rejected => new EInvoiceAdapterResult { Outcome = EInvoiceAdapterOutcome.Rejected, Code = "TAX_CODE", Message = "Mã số thuế người mua không hợp lệ", RequestPayload = "sign", ResponsePayload = "rejected" },
            _ => new EInvoiceAdapterResult { Outcome = EInvoiceAdapterOutcome.Unknown, Message = "Mất kết nối với nhà cung cấp", RequestPayload = "sign", ResponsePayload = "timeout" },
        });
    }

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> QueryAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct)
    {
        QueryCalls++;
        BeforeQueryReturns?.Invoke();
        return Task.FromResult(QueryState == EInvoiceQueryState.Issued
            ? Issued(document, EInvoiceQueryState.Issued)
            : new EInvoiceAdapterResult { Outcome = EInvoiceAdapterOutcome.Success, QueryState = QueryState, RequestPayload = "query", ResponsePayload = QueryState.ToString() });
    }

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> CreateDraftAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> AdjustAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> ReplaceAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> CancelAsync(EInvoiceAdapterContext context, EInvoiceDocument document, string reason, CancellationToken ct) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<EInvoiceAdapterResult> PreviewDraftAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct) => throw new NotSupportedException();

    private static EInvoiceAdapterResult Issued(EInvoiceDocument document, EInvoiceQueryState? state = null) => new()
    {
        Outcome = EInvoiceAdapterOutcome.Success, QueryState = state, InvoiceNumber = document.Invoice.Id.ToString("D7", System.Globalization.CultureInfo.InvariantCulture),
        LookupCode = "LOOKUP", ProviderInvoiceId = "P-" + document.Invoice.Id, RequestPayload = "sign", ResponsePayload = "ok",
    };
}

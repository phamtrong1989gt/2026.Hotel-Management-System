namespace App.Modules.PMS.Application;

/// <summary>Kết quả CHUẨN HOÁ của một lệnh bộ chuyển đổi (R-09-02-30, 32). <see cref="RequestPayload"/> / <see cref="ResponsePayload"/> đi vào <c>EInvoiceProviderLog</c> nguyên văn (D90).</summary>
public sealed class EInvoiceAdapterResult
{
    /// <summary>Loại kết quả.</summary>
    public EInvoiceAdapterOutcome Outcome { get; init; }

    /// <summary>Có gọi nhà cung cấp thật sự không (false ⇒ Từ chối rõ TRƯỚC khi gọi, KHÔNG ghi log — R-09-02-31, R-09-03-6).</summary>
    public bool Called { get; init; } = true;

    /// <summary>Mã lỗi chuẩn (vd <c>NGAY_PHAT_HANH</c>) hoặc mã nhà cung cấp.</summary>
    public string? Code { get; init; }

    /// <summary>Thông điệp rút gọn ≤ 500.</summary>
    public string? Message { get; init; }

    /// <summary>Trạng thái theo Tra cứu.</summary>
    public EInvoiceQueryState? QueryState { get; init; }

    /// <summary>Số hoá đơn (không kèm ký hiệu).</summary>
    public string? InvoiceNumber { get; init; }

    /// <summary>Mã tra cứu.</summary>
    public string? LookupCode { get; init; }

    /// <summary>Mã cơ quan thuế.</summary>
    public string? TaxAuthorityCode { get; init; }

    /// <summary>Mã chính bên nhà cung cấp.</summary>
    public string? ProviderInvoiceId { get; init; }

    /// <summary>Giờ phát hành nhà cung cấp trả.</summary>
    public DateTime? IssuedAt { get; init; }

    /// <summary>Mã tham chiếu mới phải ghi vào <c>EInvoiceProviderRef</c> trước lệnh kế tiếp.</summary>
    public IReadOnlyDictionary<string, string> NewRefs { get; init; } = new Dictionary<string, string>();

    /// <summary>Nội dung gửi.</summary>
    public string? RequestPayload { get; init; }

    /// <summary>Nội dung nhận.</summary>
    public string? ResponsePayload { get; init; }

    /// <summary>File (xem trước) — CHỈ trong bộ nhớ, không lưu (R-09-01-50).</summary>
    public byte[]? File { get; init; }

    /// <summary>Dựng kết quả Từ chối rõ TRƯỚC khi gọi (không ghi log).</summary>
    /// <param name="code">Mã.</param>
    /// <param name="message">Thông điệp.</param>
    /// <returns>Kết quả.</returns>
    public static EInvoiceAdapterResult RejectBeforeCall(string code, string message)
        => new() { Outcome = EInvoiceAdapterOutcome.Rejected, Called = false, Code = code, Message = EInvoiceRules.Shorten(message) };
}

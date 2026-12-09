using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bảng khả năng của MỘT bộ chuyển đổi đã cài (DC-21, mục 6 SRS; DEV CHỐT 2) — module KHÔNG gọi thao tác khai là không có (R-09-02-30). Khả năng chưa xác nhận khai là KHÔNG có.
/// </summary>
public sealed record EInvoiceAdapterCapabilities
{
    /// <summary>Kiểu phát hành (khả năng 1).</summary>
    public EInvoiceIssueMode IssueMode { get; init; }

    /// <summary>Có Tra cứu (khả năng 2).</summary>
    public bool SupportsQuery { get; init; }

    /// <summary>Có Huỷ hoá đơn đã phát hành (3a).</summary>
    public bool SupportsCancel { get; init; }

    /// <summary>Có Điều chỉnh (3b).</summary>
    public bool SupportsAdjust { get; init; }

    /// <summary>Có Thay thế (3c).</summary>
    public bool SupportsReplace { get; init; }

    /// <summary>Số loại thuế suất tối đa mỗi hoá đơn (4); null = nhiều.</summary>
    public int? MaxTaxRatesPerInvoice { get; init; }

    /// <summary>Loại thuế suất gửi được (5).</summary>
    public IReadOnlyList<ETaxRateType> TaxRateTypes { get; init; } = [];

    /// <summary>Hỗ trợ dòng chiết khấu (6).</summary>
    public bool SupportsDiscountLine { get; init; }

    /// <summary>Cần mã hàng từng dòng (7).</summary>
    public bool RequiresItemCode { get; init; }

    /// <summary>Số dòng tối đa (8); null = dùng trần ở Thiết lập.</summary>
    public int? MaxLines { get; init; }

    /// <summary>Nhà cung cấp tự gửi email người mua (11) — khi true KHÔNG gửi trường email (R-09-02-34).</summary>
    public bool ProviderSendsEmail { get; init; }

    /// <summary>Trả mã cơ quan thuế (12).</summary>
    public bool ReturnsTaxAuthorityCode { get; init; }

    /// <summary>Người bán theo tài khoản (15) — cần khoá AccountTaxCode khớp người bán (R-09-02-29).</summary>
    public bool SellerByAccount { get; init; }

    /// <summary>Thời hạn khoá chống trùng (16); null = không khai.</summary>
    public TimeSpan? DedupWindow { get; init; }

    /// <summary>Xem trước nháp (20).</summary>
    public bool SupportsPreviewDraft { get; init; }

    /// <summary>Đòi văn bản thoả thuận khi điều chỉnh / thay thế / huỷ (R-09-03-6).</summary>
    public bool RequiresAgreementDocument { get; init; }

    /// <summary>Bắt buộc ApiUsername.</summary>
    public bool RequiresUsername { get; init; }

    /// <summary>Bắt buộc ApiSecret.</summary>
    public bool RequiresSecret { get; init; }

    /// <summary>Khoá riêng bắt buộc (14).</summary>
    public IReadOnlyList<string> RequiredKeys { get; init; } = [];

    /// <summary>Chỉ chạy với cấu hình nhãn Thử (bộ giả lập — DEV CHỐT 2).</summary>
    public bool TestEnvironmentOnly { get; init; }
}

namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT giao diện bộ chuyển đổi nhà cung cấp hoá đơn (DEV CHỐT 2, EP-02, DC-21): ký / phát hành, huỷ, điều chỉnh, thay thế, tra cứu, xem trước + bảng khả năng.
/// Hợp đồng (R-09-02-30): nhận <see cref="EInvoiceDocument"/> + <see cref="EInvoiceAdapterContext"/>; KHÔNG đọc / ghi bảng nào (dịch vụ ghi <c>EInvoiceProviderLog</c> / <c>EInvoiceProviderRef</c>);
/// KHÔNG ném ngoại lệ lên giao diện — mọi lỗi mạng / quá 60 giây chuẩn hoá thành <see cref="EInvoiceAdapterOutcome.Unknown"/>; dịch vụ KHÔNG gọi thao tác mà <see cref="Capabilities"/> khai không có.
/// Bộ thật <c>MINVOICE</c> / <c>FAST</c> / <c>VIETTEL</c> CHƯA cài (OQ-M09-001) ⇒ không đăng ký ⇒ <c>PROVIDER_ADAPTER_MISSING</c> (fail-closed).
/// </summary>
public interface IEInvoiceAdapter
{
    /// <summary>Mã nhà cung cấp (khớp <c>EInvoiceProviderConfig.ProviderCode</c>, đúng chữ).</summary>
    string ProviderCode { get; }

    /// <summary>Bảng khả năng.</summary>
    EInvoiceAdapterCapabilities Capabilities { get; }

    /// <summary>Hàm làm gì: tạo nháp ở nhà cung cấp (chỉ bộ hai bước — R-09-02-24). Tham số: ngữ cảnh, ảnh chụp, token. Trả về: kết quả chuẩn hoá (NewRefs = mã tạo nháp). Tác dụng phụ: gọi mạng (bộ thật).</summary>
    /// <param name="context">Cấu hình.</param>
    /// <param name="document">Ảnh chụp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<EInvoiceAdapterResult> CreateDraftAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct);

    /// <summary>Hàm làm gì: ký và phát hành (một bước) hoặc ký nháp đã tạo (hai bước). Tham số / trả về: như trên. Tác dụng phụ: gọi mạng.</summary>
    /// <param name="context">Cấu hình.</param>
    /// <param name="document">Ảnh chụp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<EInvoiceAdapterResult> SignAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct);

    /// <summary>Hàm làm gì: phát hành hoá đơn điều chỉnh kèm mã của gốc (R-09-02-25). Tác dụng phụ: gọi mạng.</summary>
    /// <param name="context">Cấu hình.</param>
    /// <param name="document">Ảnh chụp (Original có giá trị).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<EInvoiceAdapterResult> AdjustAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct);

    /// <summary>Hàm làm gì: phát hành hoá đơn thay thế kèm mã của gốc (R-09-02-25). Tác dụng phụ: gọi mạng.</summary>
    /// <param name="context">Cấu hình.</param>
    /// <param name="document">Ảnh chụp (Original có giá trị).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<EInvoiceAdapterResult> ReplaceAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct);

    /// <summary>Hàm làm gì: huỷ hoá đơn đã phát hành (R-09-03-15). Tham số: <paramref name="reason"/> — lý do. Tác dụng phụ: gọi mạng.</summary>
    /// <param name="context">Cấu hình.</param>
    /// <param name="document">Ảnh chụp hoá đơn bị huỷ.</param>
    /// <param name="reason">Lý do.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<EInvoiceAdapterResult> CancelAsync(EInvoiceAdapterContext context, EInvoiceDocument document, string reason, CancellationToken ct);

    /// <summary>Hàm làm gì: tra cứu theo <c>IssueRequestId</c> / <c>ProviderInvoiceId</c> (R-09-02-20). Trả về: <see cref="EInvoiceAdapterResult.QueryState"/> khi Thành công. Tác dụng phụ: gọi mạng.</summary>
    /// <param name="context">Cấu hình.</param>
    /// <param name="document">Ảnh chụp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<EInvoiceAdapterResult> QueryAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct);

    /// <summary>Hàm làm gì: xem trước nháp — nhà cung cấp dựng file, KHÔNG lưu hoá đơn (R-09-01-47). Trả về: <see cref="EInvoiceAdapterResult.File"/> khi Thành công. Tác dụng phụ: gọi mạng.</summary>
    /// <param name="context">Cấu hình hiệu lực.</param>
    /// <param name="document">Ảnh chụp tạm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<EInvoiceAdapterResult> PreviewDraftAsync(EInvoiceAdapterContext context, EInvoiceDocument document, CancellationToken ct);
}

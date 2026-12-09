using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-12 — bên đăng ký của MOD-09 (F-09-06 R-09-06-46; EP-12: module chủ dữ liệu tự thêm; A-146): MOD-06 hỏi khi hoàn tác Check-out (K11) / Huỷ - NoShow (K12).
/// Đơn có ít nhất một dòng <c>EInvoiceReservation</c> với <c>IsLocked</c> true (bill nằm trong hoá đơn đã ký / phát hành) ⇒ vướng Chặn <c>DON_CO_BILL_TRONG_HOA_DON</c>
/// «Đơn [BookingReference] có bill nằm trong hoá đơn [InvoiceNumber hoặc chưa có số] còn hiệu lực, hãy thay thế hoặc huỷ hoá đơn trước khi hoàn tác». Hoá đơn Nháp, Đã huỷ, Đã thay thế KHÔNG vướng
/// (ký / phát hành đặt <c>IsLocked</c>, huỷ / thay thế bỏ — <c>EInvoiceService.Sign</c> / <c>.Issue</c>; lọc thêm theo trạng thái hoá đơn để chắc chắn [AI-PROPOSED]). CHỈ ĐỌC, repository có phạm vi khách sạn.
/// </summary>
public sealed class EInvoiceReservationUndoGateCheck : IReservationInvoiceGate
{
    /// <summary>Mã vướng của MOD-09 (R-09-06-46).</summary>
    public const string CodeBillInInvoice = "DON_CO_BILL_TRONG_HOA_DON";

    /// <summary>Số hoá đơn tối đa nêu trong câu báo; còn lại ghi «và N hoá đơn khác» [AI-PROPOSED].</summary>
    public const int MaxShownInvoices = 5;

    private static readonly EInvoiceStatus[] NotBlocking = [EInvoiceStatus.Draft, EInvoiceStatus.Cancelled, EInvoiceStatus.Replaced];

    private readonly IEInvoiceReservationRepository _invoiceBills;
    private readonly IEInvoiceRepository _invoices;

    /// <summary>Hàm làm gì: dựng bên kiểm. Tham số: bảng bill trong hoá đơn; hoá đơn (cả hai có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="invoiceBills">Dòng <c>EInvoiceReservation</c>.</param>
    /// <param name="invoices">Hoá đơn (đọc trạng thái + số).</param>
    public EInvoiceReservationUndoGateCheck(IEInvoiceReservationRepository invoiceBills, IEInvoiceRepository invoices)
    {
        _invoiceBills = invoiceBills;
        _invoices = invoices;
    }

    /// <inheritdoc />
    public async Task<ReservationInvoiceGateIssue?> CheckAsync(int reservationId, string? bookingReference, CancellationToken ct = default)
    {
        var invoiceIds = (await _invoiceBills.GetAllAsync(x => x.ReservationId == reservationId && x.IsLocked, ct)).Select(x => x.EInvoiceId).Distinct().ToList();
        if (invoiceIds.Count == 0)
            return null;
        var live = (await _invoices.SearchAsync(x => invoiceIds.Contains(x.Id) && !NotBlocking.Contains(x.Status), q => q.OrderBy(x => x.Id),
            select: x => new { x.Id, x.InvoiceNumber }, cancellationToken: ct)).ToList();
        if (live.Count == 0)
            return null;
        var shown = live.Take(MaxShownInvoices).Select(x => string.IsNullOrWhiteSpace(x.InvoiceNumber) ? "chưa có số" : x.InvoiceNumber).ToList();
        var more = live.Count > shown.Count ? $" và {live.Count - shown.Count} hoá đơn khác" : string.Empty;
        return new ReservationInvoiceGateIssue(CodeBillInInvoice,
            $"Đơn {bookingReference} có bill nằm trong hoá đơn {string.Join(", ", shown)}{more} còn hiệu lực, hãy thay thế hoặc huỷ hoá đơn trước khi hoàn tác");
    }
}

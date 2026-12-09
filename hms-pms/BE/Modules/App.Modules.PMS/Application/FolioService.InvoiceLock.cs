using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <summary>GATE-07 / GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-44, 45; #35 DEV CHỐT 2a): null ⇒ không kiểm (rig test cũ). Bản thật do MOD-09 đăng ký đè bản mặc định «không vướng».</summary>
    private readonly IFolioInvoiceLockGate? _invoiceLockGate;

    /// <summary>
    /// Hàm làm gì: GATE-09 phần hoá đơn — hỏi MOD-09 bill đích của dòng ghi có nằm trong hoá đơn còn hiệu lực không. Gọi NGAY SAU <c>CheckTarget</c> (đã dưới khoá Reservation), TRƯỚC lần ghi đầu.
    /// Tham số: đơn, Folio (null = MAIN), trang; token huỷ. Trả về: (mã, câu) của vướng Chặn hoặc null. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<(string Code, string Message)?> InvoiceLockedTargetAsync(int reservationId, int? folioReservationRoomId, int page, CancellationToken ct)
    {
        if (_invoiceLockGate is null)
            return null;
        var issue = await _invoiceLockGate.CheckPostAsync(new FolioInvoiceBill(reservationId, folioReservationRoomId, page), ct);
        return issue is null ? null : (issue.Code, issue.Message);
    }

    /// <summary>
    /// Hàm làm gì: GATE-07 phần hoá đơn — hỏi MOD-09 các giao dịch gốc (đã nạp DƯỚI khoá độc quyền) của lệnh huỷ / chuyển. Tham số: thao tác, giao dịch gốc, bill đích (chuyển); token huỷ.
    /// Trả về: vướng Chặn (rỗng nếu đạt). Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<IReadOnlyList<FolioInvoiceLockIssue>> InvoiceLockedTransactionsAsync(FolioInvoiceLockOperation operation, IEnumerable<Transaction> roots, FolioInvoiceBill? target, CancellationToken ct)
    {
        if (_invoiceLockGate is null)
            return [];
        // R-09-06-44 đọc HẸP (fail-closed, decisions #21): kiểm MỌI giao dịch được chọn, kể cả dòng điều chỉnh XF-22 đã có — «kiểm bằng GATE-09» là lối TẠO dòng XF-22; Chuyển luôn kiểm bill đích.
        var list = roots.Select(x => new FolioInvoiceLockTransaction(x.Id, new FolioInvoiceBill(x.ReservationId, x.FolioReservationRoomId, x.Page))).ToList();
        return list.Count == 0 && target is null ? [] : await _invoiceLockGate.CheckTransactionsAsync(operation, list, target, ct);
    }
}

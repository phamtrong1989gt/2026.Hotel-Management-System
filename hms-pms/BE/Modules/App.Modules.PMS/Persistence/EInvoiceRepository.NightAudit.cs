using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

public partial class EInvoiceRepository
{
    private static readonly EInvoiceStatus[] SignedStatuses = [EInvoiceStatus.Signed, EInvoiceStatus.Issued, EInvoiceStatus.Adjusted];

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] F-09-06 R-09-06-47 (NA-30 a), R-09-06-11 (bộ lọc Kiểm Đóng ngày = 1), R-09-06-53 (Rà soát theo ngày): hoá đơn Signed / Issued / Adjusted của khách sạn có <c>SignedAt</c> trong khoảng NỬA MỞ
    /// (<paramref name="signedAfter"/>, <paramref name="signedUpTo"/>] và <c>TotalAmount</c> khác tổng <c>Total</c> của mọi giao dịch nguồn — so từng đồng. MỘT truy vấn tổng hợp TẠI CSDL (A-123(3); #35 EXTRA).
    /// [Side-effect] Chỉ đọc. Ba bảng con / giao dịch đọc qua bộ lọc khách sạn toàn cục của <c>HotelScopedDbContext</c>, khoá nối là Id hoá đơn đã lọc phạm vi.
    /// </remarks>
    public async Task<List<EInvoiceSourceMismatchRow>> GetSourceMismatchesAsync(DateTime signedAfter, DateTime signedUpTo, CancellationToken ct = default)
    {
        var invoices = (await ScopedQueryAsync(ct)).AsNoTracking();
        var items = _context.Set<EInvoiceItem>().AsNoTracking();          // hotel-scope-ok: bộ lọc khách sạn toàn cục của HotelScopedDbContext; nối theo Id hoá đơn đã lọc phạm vi
        var sources = _context.Set<EInvoiceItemSource>().AsNoTracking();  // hotel-scope-ok: như trên
        var transactions = _context.Set<Transaction>().AsNoTracking();    // hotel-scope-ok: như trên (VW-05 chưa công bố đủ cột — backlog EInvoice)
        var rows = await invoices
            .Where(x => SignedStatuses.Contains(x.Status) && x.SignedAt != null && x.SignedAt > signedAfter && x.SignedAt <= signedUpTo)
            .Select(x => new EInvoiceSourceMismatchRow
            {
                Id = x.Id, InvoiceNumber = x.InvoiceNumber, Status = x.Status, SignedAt = x.SignedAt, TotalAmount = x.TotalAmount,
                SourceTotal = transactions
                    .Where(t => items.Any(i => i.EInvoiceId == x.Id && i.TransactionId == t.Id) || sources.Any(s => s.EInvoiceId == x.Id && s.TransactionId == t.Id))
                    .Sum(t => (decimal?)t.Total) ?? 0m,
                CreatedUser = x.CreatedUser, UpdatedUser = x.UpdatedUser, CreatedDate = x.CreatedDate, UpdatedDate = x.UpdatedDate,
            })
            .Where(x => x.TotalAmount != x.SourceTotal)   // so từng đồng TẠI CSDL (R-09-06-47)
            .OrderBy(x => x.SignedAt).ThenBy(x => x.Id)
            .ToListAsync(ct);
        return rows;
    }
}

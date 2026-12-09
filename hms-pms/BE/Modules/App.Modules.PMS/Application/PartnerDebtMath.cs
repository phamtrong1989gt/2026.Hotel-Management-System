using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Công thức công nợ đối tác (F-08-11, R-08-11-10…14) — HÀM THUẦN, không đọc CSDL: dịch vụ, VW-20 và test dùng chung một chỗ.
/// </summary>
public static class PartnerDebtMath
{
    /// <summary>EReferentType.Edit — dòng đối ứng đảo dấu / điều chỉnh trỏ về giao dịch gốc (F-08-08).</summary>
    public const byte ReferentEdit = 2;

    /// <summary>Dòng đối ứng (đảo dấu / điều chỉnh) — không hiện thành một khoản nợ riêng (R-08-11-11).</summary>
    /// <param name="row">Dòng Receivable.</param>
    /// <returns>true khi là dòng đối ứng.</returns>
    public static bool IsCounter(FolioReceivableRow row) => row.ReferentType == ReferentEdit && row.ReferentId is not null;

    /// <summary>
    /// Hàm làm gì: tính công nợ còn lại, dư chưa phân bổ, bốn thẻ tuổi nợ và phần còn nợ từng Receivable gốc của MỘT đối tác tại ngày <paramref name="asOf"/>.
    /// Tham số: <paramref name="partnerId"/> — đối tác; <paramref name="rows"/> — Receivable của đối tác (mọi trang); <paramref name="receipts"/> — phiếu của đối tác (Kind 0 và 1);
    /// <paramref name="allocations"/> — dòng phân bổ của các phiếu đó; <paramref name="asOf"/> — ngày D (so theo phần ngày).
    /// Trả về: <see cref="PartnerDebtLedger"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="rows">Dòng Receivable của đối tác.</param>
    /// <param name="receipts">Phiếu thu / phiếu đảo của đối tác.</param>
    /// <param name="allocations">Dòng phân bổ của các phiếu.</param>
    /// <param name="asOf">Ngày D.</param>
    /// <returns>Sổ công nợ tại D.</returns>
    /// <remarks>
    /// [Rule] R-08-11-10: Công nợ = −Σ Total (Receivable hiệu lực ≤ D, trang ≠ 100) − Σ Amount (phiếu thu ≤ D) + Σ Amount (phiếu đảo ≤ D).
    /// R-08-11-11: phần còn nợ gốc = |Total| − đã đảo dấu (dòng đối ứng ≤ D) − phân bổ của phiếu chưa bị đảo tại D. R-08-11-12: dư = Σ (Amount − phân bổ) của phiếu chưa bị đảo.
    /// R-08-11-13: cặp huỷ nằm ở trang 100 nên không vào tổng. R-08-11-14: tuổi = D − ngày ghi nợ; 0–30 · 31–60 · 61–90 · &gt; 90.
    /// </remarks>
    public static PartnerDebtLedger Compute(int partnerId, IReadOnlyList<FolioReceivableRow> rows, IReadOnlyList<PartnerReceipt> receipts, IReadOnlyList<PartnerReceiptAllocation> allocations, DateTime asOf)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(receipts);
        ArgumentNullException.ThrowIfNull(allocations);
        var d = asOf.Date;

        var receiptsAt = receipts.Where(x => x.DateSystem.Date <= d).ToList();
        var reversedAt = receiptsAt.Where(x => x.Kind == PartnerReceiptRules.KindReversal && x.ReversesReceiptId is not null).Select(x => x.ReversesReceiptId!.Value).ToHashSet();
        var active = receiptsAt.Where(x => x.Kind == PartnerReceiptRules.KindReceipt && !reversedAt.Contains(x.Id)).ToList();
        var activeIds = active.Select(x => x.Id).ToHashSet();
        var activeAllocations = allocations.Where(x => activeIds.Contains(x.PartnerReceiptId)).ToList();
        var allocatedByTx = activeAllocations.GroupBy(x => x.TransactionId).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
        var allocatedByReceipt = activeAllocations.GroupBy(x => x.PartnerReceiptId).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        var effective = rows.Where(x => x.Page != FolioRules.CancelledPage && x.DateSystem.Date <= d).ToList();
        var counterSums = effective.Where(IsCounter).GroupBy(x => x.ReferentId!.Value).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));

        var lines = effective.Where(x => !IsCounter(x))
            .OrderBy(x => x.DateSystem).ThenBy(x => x.Id)
            .Select(root =>
            {
                var amount = Math.Abs(root.Total);
                var counter = counterSums.GetValueOrDefault(root.Id);
                var reversed = root.Total < 0 ? counter : -counter;
                var allocated = allocatedByTx.GetValueOrDefault(root.Id);
                return new PartnerDebtLine(root.Id, root.ReservationId, root.BookingReference, root.DateSystem.Date, Math.Max((d - root.DateSystem.Date).Days, 0), amount, reversed, allocated, amount - reversed - allocated);
            })
            .ToList();

        var debt = -effective.Sum(x => x.Total)
                   - receiptsAt.Where(x => x.Kind == PartnerReceiptRules.KindReceipt).Sum(x => x.Amount)
                   + receiptsAt.Where(x => x.Kind == PartnerReceiptRules.KindReversal).Sum(x => x.Amount);
        var unallocated = active.Sum(x => x.Amount - allocatedByReceipt.GetValueOrDefault(x.Id));

        decimal Bucket(int from, int to) => lines.Where(x => x.AgeDays >= from && x.AgeDays <= to).Sum(x => Math.Max(x.Outstanding, 0));
        return new PartnerDebtLedger(partnerId, d, debt, unallocated, Bucket(0, 30), Bucket(31, 60), Bucket(61, 90), Bucket(91, int.MaxValue), lines, rows.Select(x => x.Id).ToHashSet());
    }

    /// <summary>
    /// Hàm làm gì: đề xuất phân bổ <paramref name="amount"/> vào các dòng còn nợ từ cũ nhất đến mới nhất (theo <c>DateSystem</c> rồi <c>Id</c>), mỗi dòng tối đa phần còn nợ, tối đa <see cref="PartnerReceiptRules.MaxAllocationLines"/> dòng (R-08-11-23, R-08-11-27).
    /// Tham số: <paramref name="lines"/> — phần còn nợ; <paramref name="amount"/> — số tiền phiếu. Trả về: «TransactionId → số phân bổ» (chỉ dòng &gt; 0). Tác dụng phụ: không.
    /// </summary>
    /// <param name="lines">Phần còn nợ từng Receivable.</param>
    /// <param name="amount">Số tiền phiếu.</param>
    /// <returns>Đề xuất phân bổ.</returns>
    public static Dictionary<int, decimal> SuggestOldestFirst(IEnumerable<PartnerDebtLine> lines, decimal amount)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var result = new Dictionary<int, decimal>();
        var left = Math.Max(amount, 0);
        foreach (var line in lines.Where(x => x.Outstanding > 0).OrderBy(x => x.DateSystem).ThenBy(x => x.TransactionId))
        {
            if (left <= 0 || result.Count >= PartnerReceiptRules.MaxAllocationLines)
                break;
            var take = Math.Min(left, line.Outstanding);
            result[line.TransactionId] = take;
            left -= take;
        }
        return result;
    }
}

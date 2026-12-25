using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="IPartnerDebtCancelCheck"/> (R-08-11-54) trên <see cref="PartnerDebtReader"/> — cùng công thức công nợ với màn và lệnh ghi của F-08-11.</summary>
public sealed class PartnerDebtCancelCheck : IPartnerDebtCancelCheck
{
    private readonly IFolioReceivableView _receivables;
    private readonly PartnerDebtReader _debts;

    /// <summary>Khởi tạo bộ kiểm.</summary>
    /// <param name="receivables">Điểm nối Receivable của Folio.</param>
    /// <param name="receipts">Repository phiếu thu / phiếu đảo.</param>
    /// <param name="allocations">Repository dòng phân bổ.</param>
    public PartnerDebtCancelCheck(IFolioReceivableView receivables, IPartnerReceiptRepository receipts, IPartnerReceiptAllocationRepository allocations)
    {
        _receivables = receivables;
        _debts = new PartnerDebtReader(receivables, receipts, allocations);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-11-54: công nợ sau huỷ = công nợ hiện tại (R-08-11-10) + Σ <c>Total</c> của các Receivable sắp huỷ cùng đối tác (Receivable gốc âm nên công nợ giảm); chỉ xét đối tác mà các dòng sắp huỷ làm công nợ GIẢM
    /// (Σ <c>Total</c> &lt; 0); công nợ sau huỷ đúng 0 thì được. Dòng đã ở trang 100 không tính (đã huỷ, GATE-07 chặn riêng). Đối tác tính theo <c>Reservation.PartnerId</c> HIỆN TẠI của đơn (R-08-11-7).
    /// </remarks>
    public async Task<IReadOnlyDictionary<int, decimal>> GetNegativeAfterCancelAsync(IReadOnlyCollection<int> receivableIds, DateTime asOf, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(receivableIds);
        var result = new Dictionary<int, decimal>();
        if (receivableIds.Count == 0)
            return result;

        var rows = (await _receivables.GetByIdsAsync(receivableIds, ct)).Where(x => x.Page != FolioRules.CancelledPage).ToList();
        foreach (var group in rows.GroupBy(x => x.PartnerId))
        {
            var drop = group.Sum(x => x.Total);
            if (drop >= 0)
                continue;
            var ledger = await _debts.LoadAsync(group.Key, asOf, ct);
            var after = ledger.Debt + drop;
            if (after >= 0)
                continue;
            foreach (var row in group.Where(x => x.Total < 0))
                result[row.Id] = after;
        }

        return result;
    }
}

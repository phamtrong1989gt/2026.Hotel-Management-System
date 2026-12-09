using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Nạp dữ liệu và tính sổ công nợ đối tác (F-08-11): Receivable QUA <see cref="IFolioReceivableView"/> (DEV CHỐT 4) + phiếu / phân bổ của module → <see cref="PartnerDebtMath.Compute"/>.
/// Dùng chung cho <c>PartnerReceiptService</c> (màn và lệnh ghi — gọi lại dưới khoá) và VW-20 (<see cref="PartnerDebtView"/>). Chỉ đọc, trong khách sạn của request (H1).
/// </summary>
public sealed class PartnerDebtReader
{
    private readonly IFolioReceivableView _receivables;
    private readonly IPartnerReceiptRepository _receipts;
    private readonly IPartnerReceiptAllocationRepository _allocations;

    /// <summary>Khởi tạo bộ đọc.</summary>
    /// <param name="receivables">Điểm nối Receivable của Folio.</param>
    /// <param name="receipts">Repository phiếu thu / phiếu đảo.</param>
    /// <param name="allocations">Repository dòng phân bổ.</param>
    public PartnerDebtReader(IFolioReceivableView receivables, IPartnerReceiptRepository receipts, IPartnerReceiptAllocationRepository allocations)
    {
        _receivables = receivables;
        _receipts = receipts;
        _allocations = allocations;
    }

    /// <summary>
    /// Hàm làm gì: sổ công nợ của MỘT đối tác tại <paramref name="asOf"/>. Tham số: <paramref name="partnerId"/>, <paramref name="asOf"/>, <paramref name="ct"/>.
    /// Trả về: sổ công nợ (đối tác không có dữ liệu ⇒ mọi số 0). Tác dụng phụ: ba lần đọc CSDL (Receivable qua Folio, phiếu, phân bổ).
    /// </summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="asOf">Ngày D.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Sổ công nợ.</returns>
    public async Task<PartnerDebtLedger> LoadAsync(int partnerId, DateTime asOf, CancellationToken ct = default)
    {
        var rows = await _receivables.GetReceivablesAsync(partnerId, ct);
        var receipts = await _receipts.GetAllAsync(x => x.PartnerId == partnerId, ct);
        var allocations = await AllocationsOfAsync(receipts, ct);
        return PartnerDebtMath.Compute(partnerId, rows, receipts, allocations, asOf);
    }

    /// <summary>
    /// Hàm làm gì: sổ công nợ của MỌI đối tác có Receivable hoặc phiếu ở khách sạn tại <paramref name="asOf"/> (M1 — R-08-11-42). Tham số: <paramref name="asOf"/>, <paramref name="ct"/>.
    /// Trả về: một sổ mỗi đối tác. Tác dụng phụ: ba lần đọc CSDL.
    /// </summary>
    /// <param name="asOf">Ngày D.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Sổ công nợ theo đối tác.</returns>
    public async Task<List<PartnerDebtLedger>> LoadAllAsync(DateTime asOf, CancellationToken ct = default)
    {
        // Ngưỡng (decisions #19): tính trong bộ nhớ trên MỌI Receivable + phiếu + phân bổ của khách sạn rồi mới lọc / phân trang ở dịch vụ. Hợp với quy mô một khách sạn
        // (đến vài chục nghìn khoản công nợ); vượt ngưỡng ~50 000 dòng thì chuyển tổng hợp xuống CSDL (backlog PartnerReceipt), không đổi công thức PartnerDebtMath.
        var rows = await _receivables.GetReceivablesAsync(null, ct);
        var receipts = await _receipts.GetAllAsync(x => x.Id > 0, ct);
        var allocations = await AllocationsOfAsync(receipts, ct);
        var rowsByPartner = rows.GroupBy(x => x.PartnerId).ToDictionary(g => g.Key, g => (IReadOnlyList<FolioReceivableRow>)g.ToList());
        var receiptsByPartner = receipts.GroupBy(x => x.PartnerId).ToDictionary(g => g.Key, g => g.ToList());
        var receiptPartner = receipts.ToDictionary(x => x.Id, x => x.PartnerId);
        var allocationsByPartner = allocations.Where(x => receiptPartner.ContainsKey(x.PartnerReceiptId)).GroupBy(x => receiptPartner[x.PartnerReceiptId]).ToDictionary(g => g.Key, g => g.ToList());

        return rowsByPartner.Keys.Union(receiptsByPartner.Keys).Order()
            .Select(id => PartnerDebtMath.Compute(id, rowsByPartner.GetValueOrDefault(id) ?? [], receiptsByPartner.GetValueOrDefault(id) ?? [], allocationsByPartner.GetValueOrDefault(id) ?? [], asOf))
            .ToList();
    }

    private async Task<List<PartnerReceiptAllocation>> AllocationsOfAsync(IReadOnlyCollection<PartnerReceipt> receipts, CancellationToken ct)
    {
        var ids = receipts.Where(x => x.Kind == PartnerReceiptRules.KindReceipt).Select(x => x.Id).ToList();
        return ids.Count == 0 ? [] : (await _allocations.GetAllAsync(x => ids.Contains(x.PartnerReceiptId), ct)).ToList();
    }
}

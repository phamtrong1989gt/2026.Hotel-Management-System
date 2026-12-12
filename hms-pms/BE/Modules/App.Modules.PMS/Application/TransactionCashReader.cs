using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hiện thực đợt 1 của <see cref="ITransactionCashReader"/>: đọc thẳng <c>Transaction</c> qua repository CÓ PHẠM VI khách sạn (giao dịch khách sạn khác không thấy). Mỗi giao dịch tính theo <c>ShiftId</c> của CHÍNH nó (R-10-05-17);
/// giao dịch đảo dấu của giao dịch tiền mặt bị huỷ thuộc ca của người huỷ nên số của ca đã đóng không đổi (R-10-02-19).
/// </summary>
public class TransactionCashReader : ITransactionCashReader
{
    private const byte ReferentCancelReversal = 1;

    private const byte ReferentEditCounterpart = 2;

    private readonly ITransactionRepository _transactions;

    /// <summary>Khởi tạo hiện thực đọc từ repository giao dịch có phạm vi khách sạn.</summary>
    /// <param name="transactions">Repository giao dịch (H1).</param>
    public TransactionCashReader(ITransactionRepository transactions) => _transactions = transactions;

    /// <inheritdoc />
    /// <remarks>[Rule] Thu tiền mặt = |Σ Total âm|, chi = Σ Total dương, chỉ nhóm <c>IsCash</c> + <c>HasRealCash</c>; dòng sửa sổ (<c>HasRealCash</c> = 0) tách riêng, KHÔNG vào thu / chi (R-10-02-17 / 19). [Side-effect] Chỉ đọc.</remarks>
    public async Task<ShiftCashAggregateDTO> AggregateAsync(int shiftId, CancellationToken ct = default)
    {
        var rows = await _transactions.GetAllAsync(x => x.ShiftId == shiftId && x.ReferentType != FolioRules.ReferentSplit, ct);   // cặp chết của lệnh chia: các phần đã mang số tiền
        var real = rows.Where(x => x.IsCash && x.HasRealCash).ToList();
        var settles = rows.Where(x => x.IsCash && !x.HasRealCash).ToList();

        var aggregate = new ShiftCashAggregateDTO
        {
            TransactionCount = rows.Count,
            CashIn = Math.Abs(real.Where(x => x.Total < 0).Sum(x => x.Total)),
            CashOut = real.Where(x => x.Total > 0).Sum(x => x.Total),
            Settles = settles.OrderBy(x => x.Id).Select(ToSettle).ToList(),
        };

        aggregate.Methods = rows.Where(x => !settles.Contains(x))
            .GroupBy(x => new { x.ServiceId, x.ServiceName, x.IsCash })
            .OrderBy(g => g.Key.ServiceName).ThenBy(g => g.Key.ServiceId)
            .Select(g => ToMethod(g.Key.ServiceId, g.Key.ServiceName, g.Key.IsCash, g.ToList()))
            .ToList();

        aggregate.Days = rows.GroupBy(x => x.DateSystem.Date)
            .OrderBy(g => g.Key)
            .Select(g => new ShiftDayRowDTO
            {
                Date = g.Key,
                CashIn = Math.Abs(g.Where(x => x.IsCash && x.HasRealCash && x.Total < 0).Sum(x => x.Total)),
                CashOut = g.Where(x => x.IsCash && x.HasRealCash && x.Total > 0).Sum(x => x.Total),
                Settle = g.Where(x => x.IsCash && !x.HasRealCash).Sum(x => x.Total),
                NonCashIn = Math.Abs(g.Where(x => !x.IsCash && x.Total < 0).Sum(x => x.Total)),
                NonCashOut = g.Where(x => !x.IsCash && x.Total > 0).Sum(x => x.Total),
            }).ToList();

        var reversals = rows.Where(x => x.IsCash && x.ReferentType is ReferentCancelReversal or ReferentEditCounterpart).ToList();
        var realReversals = reversals.Where(x => x.HasRealCash).ToList();
        aggregate.Reversals = new ShiftReversalDTO
        {
            RealCount = realReversals.Count,
            RealTotal = realReversals.Sum(x => x.Total),
            Settles = reversals.Where(x => !x.HasRealCash).OrderBy(x => x.Id).Select(ToSettle).ToList(),
        };
        return aggregate;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Phân trang Ở CSDL (A-108 điểm 4): <c>SearchPagedAsync</c> sắp <c>CreatedDate</c> rồi <c>Id</c> tăng dần, tổng số dòng do repository đếm; số trang vượt tổng ⇒ danh sách rỗng kèm tổng (R-10-05 «Ngoại lệ»). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftTransactionDTO>>> ListAsync(int shiftId, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(pageIndex, 1);
        var data = await _transactions.SearchPagedAsync(page, pageSize, x => x.ShiftId == shiftId && x.ReferentType != FolioRules.ReferentSplit, q => q.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id), cancellationToken: ct);
        var rows = (data.Data ?? []).Select(x => new ShiftTransactionDTO
        {
            Id = x.Id, CreatedDate = x.CreatedDate, DateSystem = x.DateSystem, ReservationId = x.ReservationId, ServiceName = x.ServiceName,
            IsCash = x.IsCash, HasRealCash = x.HasRealCash, PaymentRef = x.PaymentRef, Total = x.Total,
        }).ToList();
        return APIResponse<List<ShiftTransactionDTO>>.CreatePaged(rows, data.Total ?? rows.Count, pageSize, page);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Điều kiện lọc = điều kiện của <see cref="AggregateAsync"/> (<c>IsCash</c> + <c>HasRealCash</c>, bỏ <c>ReferentSplit</c>), thu = Total &lt; 0, hoàn = Total &gt; 0; sắp mới nhất trước. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ShiftCashLineDTO>>> ListCashLinesAsync(int shiftId, bool receipts, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(pageIndex, 1);
        var data = await _transactions.SearchPagedAsync(
            page, pageSize,
            x => x.ShiftId == shiftId && x.ReferentType != FolioRules.ReferentSplit && x.IsCash && x.HasRealCash && (receipts ? x.Total < 0 : x.Total > 0),
            q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id), cancellationToken: ct);
        var rows = (data.Data ?? []).Select(x => new ShiftCashLineDTO
        {
            Id = x.Id, CreatedDate = x.CreatedDate, DateSystem = x.DateSystem, Content = x.ServiceName, Note = x.PaymentRef, ReservationId = x.ReservationId, Amount = Math.Abs(x.Total),
        }).ToList();
        return APIResponse<List<ShiftCashLineDTO>>.CreatePaged(rows, data.Total ?? rows.Count, pageSize, page);
    }

    private static ShiftMethodRowDTO ToMethod(int serviceId, string serviceName, bool isCash, List<Transaction> group)
    {
        var receipts = group.Where(x => x.Total < 0).ToList();
        var payments = group.Where(x => x.Total > 0).ToList();
        var receiptTotal = Math.Abs(receipts.Sum(x => x.Total));
        var paymentTotal = payments.Sum(x => x.Total);
        return new ShiftMethodRowDTO
        {
            ServiceId = serviceId, ServiceName = serviceName, IsCash = isCash,
            ReceiptCount = receipts.Count, ReceiptTotal = receiptTotal,
            PaymentCount = payments.Count, PaymentTotal = paymentTotal, Net = receiptTotal - paymentTotal,
        };
    }

    private static ShiftSettleRowDTO ToSettle(Transaction x) => new() { TransactionId = x.Id, DateSystem = x.DateSystem, ServiceName = x.ServiceName, Total = x.Total };
}

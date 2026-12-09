using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IFolioReceivableView"/> (điểm nối hẹp Folio → Thu công nợ đối tác, DEV CHỐT 4 A-115): đọc <c>Transaction</c> Receivable + <c>Reservation</c> qua repository có phạm vi H1, khoá qua <see cref="IFolioRowLock"/>. KHÔNG ghi.
/// </summary>
public sealed class FolioReceivableView : IFolioReceivableView
{
    private const byte NaturePayment = 1;
    private const byte KindReceivable = 3;

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRepository _reservations;
    private readonly IFolioRowLock _rowLock;

    private sealed record TxRow(int Id, int ReservationId, DateTime DateSystem, decimal Total, int Page, int? ReferentId, byte? ReferentType);

    private sealed record OrderRow(int Id, int PartnerId, string BookingReference);

    /// <summary>Khởi tạo view; mọi phụ thuộc là repository / khoá có phạm vi của request.</summary>
    /// <param name="transactions">Repository giao dịch (chỉ đọc).</param>
    /// <param name="reservations">Repository đơn (chỉ đọc).</param>
    /// <param name="rowLock">Khoá hàng của Folio (TX-05 / TX-07 / TX-19).</param>
    public FolioReceivableView(ITransactionRepository transactions, IReservationRepository reservations, IFolioRowLock rowLock)
    {
        _transactions = transactions;
        _reservations = reservations;
        _rowLock = rowLock;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-11-7 / 10: đơn của đối tác theo <c>Reservation.PartnerId</c> HIỆN TẠI; đơn khách sạn khác không thấy (bộ lọc H1).</remarks>
    public async Task<IReadOnlyList<FolioReceivableRow>> GetReceivablesAsync(int? partnerId, CancellationToken ct = default)
    {
        List<TxRow> rows;
        Dictionary<int, OrderRow> orders;
        if (partnerId is { } partner)
        {
            orders = (await _reservations.SearchAsync(predicate: x => x.PartnerId == partner, select: x => new OrderRow(x.Id, x.PartnerId, x.BookingReference), cancellationToken: ct)).ToDictionary(x => x.Id);
            var ids = orders.Keys.ToList();
            if (ids.Count == 0)
                return [];
            rows = await _transactions.SearchAsync(x => x.Nature == NaturePayment && x.PaymentKind == KindReceivable && ids.Contains(x.ReservationId), null,
                x => new TxRow(x.Id, x.ReservationId, x.DateSystem, x.Total, x.Page, x.ReferentId, x.ReferentType), ct);
        }
        else
        {
            // Ngưỡng (decisions #19): M1 cần công nợ của MỌI đối tác ⇒ đọc mọi Receivable của khách sạn (một câu chiếu cột, chỉ Nature 1 / PaymentKind 3 — số dòng = số khoản công nợ, nhỏ hơn rất nhiều tổng giao dịch).
            // Khi một khách sạn vượt ~50 000 Receivable thì chuyển sang tổng hợp GROUP BY ở CSDL (backlog PartnerReceipt) — R-08-11-10 «luôn tính ra» vẫn giữ.
            rows = await _transactions.SearchAsync(x => x.Nature == NaturePayment && x.PaymentKind == KindReceivable, null,
                x => new TxRow(x.Id, x.ReservationId, x.DateSystem, x.Total, x.Page, x.ReferentId, x.ReferentType), ct);
            var ids = rows.Select(x => x.ReservationId).Distinct().ToList();
            orders = ids.Count == 0 ? [] : (await _reservations.SearchAsync(predicate: x => ids.Contains(x.Id), select: x => new OrderRow(x.Id, x.PartnerId, x.BookingReference), cancellationToken: ct)).ToDictionary(x => x.Id);
        }

        return rows.Where(x => orders.ContainsKey(x.ReservationId))
            .OrderBy(x => x.DateSystem).ThenBy(x => x.Id)
            .Select(x => new FolioReceivableRow(x.Id, x.ReservationId, orders[x.ReservationId].PartnerId, orders[x.ReservationId].BookingReference, x.DateSystem, x.Total, x.Page, x.ReferentId, x.ReferentType))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FolioReceivableRow>> GetByIdsAsync(IReadOnlyCollection<int> transactionIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transactionIds);
        var ids = transactionIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var rows = await _transactions.SearchAsync(x => ids.Contains(x.Id) && x.Nature == NaturePayment && x.PaymentKind == KindReceivable, null,
            x => new TxRow(x.Id, x.ReservationId, x.DateSystem, x.Total, x.Page, x.ReferentId, x.ReferentType), ct);
        var orderIds = rows.Select(x => x.ReservationId).Distinct().ToList();
        var orders = orderIds.Count == 0 ? [] : (await _reservations.SearchAsync(predicate: x => orderIds.Contains(x.Id), select: x => new OrderRow(x.Id, x.PartnerId, x.BookingReference), cancellationToken: ct)).ToDictionary(x => x.Id);
        return rows.Where(x => orders.ContainsKey(x.ReservationId))
            .Select(x => new FolioReceivableRow(x.Id, x.ReservationId, orders[x.ReservationId].PartnerId, orders[x.ReservationId].BookingReference, x.DateSystem, x.Total, x.Page, x.ReferentId, x.ReferentType))
            .ToList();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-11-21: so với giao dịch Payment (<c>Nature</c> 1) chưa huỷ; cùng cách tra của F-08-03 (R-08-03-19).</remarks>
    public async Task<bool> HasPaymentRefAsync(int serviceId, string paymentRef, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(paymentRef);
        var same = await _transactions.SearchTopAsync(1, x => x.Nature == NaturePayment && x.ServiceId == serviceId && x.PaymentRef == paymentRef && x.Page != FolioRules.CancelledPage,
            q => q.OrderByDescending(x => x.Id), cancellationToken: ct);
        return same.Any();
    }

    /// <inheritdoc />
    public Task LockReceivablesAsync(IReadOnlyCollection<int> transactionIds, TimeSpan timeout, CancellationToken ct = default)
        => _rowLock.LockTransactionsAsync(transactionIds, timeout, ct);
}

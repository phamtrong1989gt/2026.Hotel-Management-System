using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hiện thực VW-05 <see cref="IFolioTransactionView"/> (MOD-08 công bố; A-116 DEV CHỐT 3): đọc bảng <c>Transaction</c> qua repository CÓ PHẠM VI khách sạn (H1) — chỉ đọc. «Đã huỷ» = trang 100 và có giao dịch đảo dấu
/// (<c>ReferentType</c> 1 trỏ về) — cùng cách nhận biết của huỷ giao dịch Folio (R-08-04, R-13-02-20); dòng đảo dấu tự nó cũng không hiệu lực.
/// </summary>
public sealed class FolioTransactionView : IFolioTransactionView
{
    private const byte ReferentCreateCancel = 1;
    private const byte KindRefund = 2;
    private const byte PostModeAdjustment = 1;

    private readonly ITransactionRepository _transactions;

    /// <summary>Hàm làm gì: dựng VW-05 trên repository giao dịch có phạm vi. Tham số: <paramref name="transactions"/> — repository <c>Transaction</c>. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    public FolioTransactionView(ITransactionRepository transactions)
    {
        _transactions = transactions;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FolioTransactionRef>> GetByIdsAsync(IReadOnlyCollection<int> transactionIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transactionIds);
        var ids = transactionIds.Where(x => x > 0).Distinct().Take(IFolioTransactionView.MaxIds).ToList();
        if (ids.Count == 0)
            return [];

        var rows = await _transactions.GetAllAsync(x => ids.Contains(x.Id), ct);
        var reversed = (await _transactions.GetAllAsync(x => x.ReferentType == ReferentCreateCancel && x.ReferentId != null && ids.Contains(x.ReferentId.Value), ct))
            .Select(x => x.ReferentId!.Value).ToHashSet();
        return rows.Select(x => ToRef(x, IsCancelled(x, reversed))).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FolioTransactionRef>> ListLinkCandidatesAsync(int reservationId, EFolioLinkKind kind, CancellationToken ct = default)
    {
        var compensation = kind == EFolioLinkKind.Compensation;
        var rows = await _transactions.SearchTopAsync(
            IFolioTransactionView.MaxCandidates,
            x => x.ReservationId == reservationId && x.Page != FolioRules.CancelledPage && (x.ReferentType == null || x.ReferentType != ReferentCreateCancel)
                 && (compensation
                     ? x.BindingCode == FolioRules.BindingCompensation && x.Total < 0
                     : x.PaymentKind == KindRefund && x.Total > 0 && x.PostMode == PostModeAdjustment),
            q => q.OrderByDescending(x => x.DateSystem).ThenByDescending(x => x.Id),
            cancellationToken: ct);
        return rows.Select(x => ToRef(x, cancelled: false)).ToList();
    }

    /// <summary>Cột hẹp của giao dịch thanh toán / tổng tiền của đơn (B3 / B4 của MOD-06).</summary>
    private sealed record MoneyRow(int Id, int? FolioReservationRoomId, int? UseReservationRoomId, int Page, byte Nature, byte? PaymentKind, string? BindingCode, string ServiceName, string? PaymentRef,
        decimal Total, DateTime DateSystem, DateTime CreatedDate, int CreatedUser, string? Note, byte? ReferentType);

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-3 / R-06-01-27 (chỉ xem), R-08-03-5 (dấu theo loại), R-08-01-13 (đã thu ròng = TotalPaid). [Side-effect] Một lần đọc, phân trang trong bộ nhớ (giao dịch thanh toán của MỘT đơn).</remarks>
    public async Task<FolioPaymentPage> ListPaymentsAsync(FolioPaymentQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var rows = await PaymentRowsAsync(query.ReservationId, ct);
        var visible = rows.Where(x => x.ReferentType != ReferentCreateCancel && (query.IncludeCancelled || x.Page != FolioRules.CancelledPage) && (query.Kind is not { } kind || x.PaymentKind == kind))
            .OrderByDescending(x => x.DateSystem).ThenByDescending(x => x.Id).ToList();
        var size = Math.Clamp(query.PageSize <= 0 ? 50 : query.PageSize, 1, IFolioTransactionView.MaxCandidates);
        var index = Math.Max(query.PageIndex, 1);
        return new FolioPaymentPage
        {
            Items = visible.Skip((index - 1) * size).Take(size)
                .Select(x => new FolioPaymentRow(x.Id, x.FolioReservationRoomId, x.UseReservationRoomId, x.Page, x.PaymentKind ?? 0, x.ServiceName, x.PaymentRef, PositiveAmount(x.PaymentKind, x.Total), x.Total,
                    x.DateSystem, x.CreatedDate, x.CreatedUser, x.Note, x.Page == FolioRules.CancelledPage))
                .ToList(),
            Total = visible.Count,
            ByKind = KindTotals(rows),
            PaidNet = -rows.Sum(x => x.Total),
        };
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-13: đã thu ròng = −Σ Total <c>Nature</c> 1; tiền phòng = Σ Total <c>Nature</c> 0 mã gán ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT (cặp huỷ trang 100 tự triệt tiêu). [Side-effect] Một lần đọc.</remarks>
    public async Task<FolioMoneyTotals> GetMoneyTotalsAsync(int reservationId, CancellationToken ct = default)
    {
        var rows = await _transactions.SearchAsync(x => x.ReservationId == reservationId && (x.Nature == 1 || (x.Nature == 0 && x.BindingCode != null && FolioRules.RoomBindings.Contains(x.BindingCode))), null,
            x => new MoneyRow(x.Id, x.FolioReservationRoomId, x.UseReservationRoomId, x.Page, x.Nature, x.PaymentKind, x.BindingCode, x.ServiceName, x.PaymentRef, x.Total, x.DateSystem, x.CreatedDate, x.CreatedUser, x.Note, x.ReferentType), ct);
        var payments = rows.Where(x => x.Nature == 1).ToList();
        return new FolioMoneyTotals(reservationId, -payments.Sum(x => x.Total), rows.Where(x => x.Nature == 0).Sum(x => x.Total), KindTotals(payments));
    }

    private Task<List<MoneyRow>> PaymentRowsAsync(int reservationId, CancellationToken ct)
        => _transactions.SearchAsync(x => x.ReservationId == reservationId && x.Nature == 1, null,
            x => new MoneyRow(x.Id, x.FolioReservationRoomId, x.UseReservationRoomId, x.Page, x.Nature, x.PaymentKind, x.BindingCode, x.ServiceName, x.PaymentRef, x.Total, x.DateSystem, x.CreatedDate, x.CreatedUser, x.Note, x.ReferentType), ct);

    /// <summary>Tổng HIỆU LỰC (không trang 100, không dòng đảo dấu) theo loại 0..3 — luôn đủ bốn phần tử.</summary>
    private static List<FolioPaymentKindTotal> KindTotals(IReadOnlyCollection<MoneyRow> payments)
    {
        var effective = payments.Where(x => x.Page != FolioRules.CancelledPage && x.ReferentType != ReferentCreateCancel).ToList();
        return Enumerable.Range(0, 4).Select(k => (byte)k)
            .Select(k => new FolioPaymentKindTotal(k, effective.Where(x => (x.PaymentKind ?? 0) == k).Sum(x => PositiveAmount(k, x.Total)), effective.Count(x => (x.PaymentKind ?? 0) == k)))
            .ToList();
    }

    /// <summary>Số tiền dương theo loại người dùng đã nhập (R-08-03-5): Refund lưu dương, các loại khác lưu âm.</summary>
    private static decimal PositiveAmount(byte? kind, decimal total) => kind == KindRefund ? total : -total;

    private static bool IsCancelled(Transaction row, HashSet<int> reversed)
        => row.ReferentType == ReferentCreateCancel || (row.Page == FolioRules.CancelledPage && reversed.Contains(row.Id));

    private static FolioTransactionRef ToRef(Transaction x, bool cancelled)
        => new(x.Id, x.HotelId, x.ReservationId, x.UseReservationRoomId, x.FolioReservationRoomId, x.ServiceName, x.BindingCode, x.PaymentKind, x.PostMode, x.Page, x.Total, x.DateSystem, x.Note, x.CreatedUser, cancelled);
}

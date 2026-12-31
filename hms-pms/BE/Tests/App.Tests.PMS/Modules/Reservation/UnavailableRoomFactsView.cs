using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>VW-06 GIẢ cho test hoàn tác (đợt 3): <see cref="GetRoomFactsAsync"/> KHÔNG trả kết quả (null — Folio không kiểm được); hàm khác chuyển cho bản thật.</summary>
public sealed class UnavailableRoomFactsView : IFolioBalanceView
{
    private readonly IFolioBalanceView _inner;

    public UnavailableRoomFactsView(IFolioBalanceView inner) => _inner = inner;

    public Task<FolioOrderBalance?> GetOrderBalanceAsync(int reservationId, DateTime? asOfDate = null, CancellationToken ct = default) => _inner.GetOrderBalanceAsync(reservationId, asOfDate, ct);

    public Task<FolioBillPageResult> GetBillsAsync(FolioBillQuery query, CancellationToken ct = default) => _inner.GetBillsAsync(query, ct);

    public Task<FolioRoomFacts?> GetRoomFactsAsync(int reservationRoomId, DateTime? checkoutDate = null, bool sameDayCheckout = false, CancellationToken ct = default) => Task.FromResult<FolioRoomFacts?>(null);

    public Task<bool> IsOrderCompletedAsync(int reservationId, CancellationToken ct = default) => _inner.IsOrderCompletedAsync(reservationId, ct);

    public Task<IReadOnlyDictionary<int, IReadOnlySet<DateTime>>> GetChargedNightsAsync(int reservationId, IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default)
        => _inner.GetChargedNightsAsync(reservationId, reservationRoomIds, ct);

    public Task<IReadOnlySet<int>> GetRoomsMissingFeeAsync(int reservationId, IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default) => _inner.GetRoomsMissingFeeAsync(reservationId, reservationRoomIds, ct);
    public Task<IReadOnlyList<int>> GetRoomsMissingNightAsync(int reservationId, DateTime night, CancellationToken ct = default) => _inner.GetRoomsMissingNightAsync(reservationId, night, ct);

    public Task<IReadOnlyList<FolioBillBalance>> GetUnsettledFinalBillsAsync(int reservationId, DateTime date, CancellationToken ct = default) => _inner.GetUnsettledFinalBillsAsync(reservationId, date, ct);

    public Task<IReadOnlyDictionary<int, decimal>> GetOrderBalancesAsync(IReadOnlyCollection<int> reservationIds, CancellationToken ct = default)
        => _inner.GetOrderBalancesAsync(reservationIds, ct);

    public Task<IReadOnlyList<int>> GetOwingReservationIdsAsync(CancellationToken ct = default) => _inner.GetOwingReservationIdsAsync(ct);

    public Task<IReadOnlyDictionary<int, FolioListMoney>> GetListMoneyAsync(IReadOnlyCollection<int> reservationIds, CancellationToken ct = default) => _inner.GetListMoneyAsync(reservationIds, ct);
}

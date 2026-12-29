using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-19 (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-55, 56). CHỈ ĐỌC. Phạm vi: phòng-đơn đã ở trạng thái cuối (Checked out / Cancelled / No-show) có <c>StatusDateSystem</c> = D,
/// hoặc có giao dịch ngày D ở Folio của nó — kể cả khi đơn còn phòng đang mở.
/// <c>SO_DU_FOLIO_PHONG_CUOI</c>: bill của Folio phòng đó khác 0. <c>THIEU_TIEN_PHONG_PHONG_CUOI</c>: phòng đã Check-out thiếu tiền phòng — thuê ngày xét TỪNG đêm
/// (ngày nhận đến trước ngày trả đã lưu, không sau D; cùng định nghĩa «đã trả» / «miễn» của GATE-03), thuê giờ cần một dòng <c>ROOM_HOUR</c> ghi sau giờ vào thực.
/// </summary>
public sealed class FolioFinalRoomNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng: bill của Folio phòng đã đóng còn số dư.</summary>
    public const string IssueBalance = "SO_DU_FOLIO_PHONG_CUOI";

    /// <summary>Mã vướng: phòng đã Check-out thiếu tiền phòng.</summary>
    public const string IssueRoomFee = "THIEU_TIEN_PHONG_PHONG_CUOI";

    private const byte ReferentEdit = 2;
    private const byte PostModeAdjustment = 1;

    private static readonly EReservationRoomStatus[] FinalStatuses = [EReservationRoomStatus.Checkout, EReservationRoomStatus.Cancel, EReservationRoomStatus.NoShow];

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomRepository _stays;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _rooms;
    private readonly IFolioBalanceView _balances;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, phòng-đơn, giá chốt, đơn, phòng; VW-22. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="prices">Repository giá chốt.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="balances">VW-06 / VW-22.</param>
    public FolioFinalRoomNightAuditCheck(ITransactionRepository transactions, IReservationRoomRepository stays, IReservationRoomPriceRepository prices, IReservationRepository reservations,
        IRoomRepository rooms, IFolioBalanceView balances)
    {
        _transactions = transactions;
        _stays = stays;
        _prices = prices;
        _reservations = reservations;
        _rooms = rooms;
        _balances = balances;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-19", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-19 «Theo ngày» — phạm vi đọc theo ngày D (số dư là số dư hiện tại).</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var scope = await ScopeAsync(_transactions, _stays, day, null, ct);
        if (scope.Count == 0)
            return NightAuditCheckResult.Pass();

        var stayIds = scope.Select(x => x.Id).ToList();
        var scoped = stayIds.ToHashSet();
        var owing = (await FolioNightAuditText.BillsAsync(_balances, scope.Select(x => x.ReservationId).ToList(), ct))
            .Where(x => x.Balance != 0 && x.FolioReservationRoomId is { } folio && scoped.Contains(folio))
            .ToList();

        // Thiếu tiền phòng: chỉ phòng đã Check-out (Cancelled / No-show không cần tiền phòng — R-08-09-56).
        var departed = scope.Where(x => x.Status == EReservationRoomStatus.Checkout).ToList();
        var missing = new Dictionary<int, string>();
        if (departed.Count > 0)
        {
            var departedIds = departed.Select(x => x.Id).ToList();
            var charges = (await _transactions.SearchAsync(
                predicate: x => x.UseReservationRoomId != null && departedIds.Contains(x.UseReservationRoomId.Value) && x.Page != FolioRules.CancelledPage
                                && (x.BindingCode == FolioRules.BindingRoomDay || x.BindingCode == FolioRules.BindingRoomHour),
                select: x => new { Stay = x.UseReservationRoomId!.Value, x.BindingCode, x.DateSystem, x.ReferentType, x.PostMode, x.CreatedDate },
                cancellationToken: ct))
                .Where(x => x.ReferentType != ReferentEdit && x.PostMode != PostModeAdjustment)   // giao dịch GỐC (R-08-09-12)
                .ToList();
            var prices = (await _prices.SearchAsync(predicate: x => departedIds.Contains(x.ReservationRoomId), select: x => new { x.ReservationRoomId, x.Date, x.IsEffective, x.Price }, cancellationToken: ct)).ToList();
            foreach (var stay in departed)
            {
                if (stay.RentalType == ERentalType.Hour)
                {
                    if (!charges.Any(x => x.Stay == stay.Id && x.BindingCode == FolioRules.BindingRoomHour && (stay.ActualCheckInTime is not { } arrived || x.CreatedDate > arrived)))
                        missing[stay.Id] = "tiền phòng theo giờ";
                    continue;
                }

                var paid = charges.Where(x => x.Stay == stay.Id && x.BindingCode == FolioRules.BindingRoomDay).Select(x => x.DateSystem.Date).ToHashSet();
                var exempt = prices.Where(x => x.ReservationRoomId == stay.Id).GroupBy(x => x.Date.Date)
                    .Where(g => g.All(x => !x.IsEffective) || g.Any(x => x.IsEffective && x.Price == 0))
                    .Select(g => g.Key)
                    .ToHashSet();
                var nights = FolioRules.MissingNights(stay.CheckInTime, stay.CheckOutTime, day, false, paid, exempt);
                if (nights.Count > 0)
                    missing[stay.Id] = $"tiền phòng đêm {string.Join(", ", nights.Select(NightAuditRules.Day))}";
            }
        }

        if (owing.Count == 0 && missing.Count == 0)
            return NightAuditCheckResult.Pass();

        var labels = await FolioNightAuditText.StayLabelsAsync(_stays, _rooms, stayIds, ct);
        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, scope.Select(x => x.ReservationId), ct);
        var closed = FolioNightAuditText.DayClosed(context);
        var issues = new List<NightAuditIssue>();
        foreach (var stay in scope.OrderBy(x => x.ReservationId).ThenBy(x => x.Id))
        {
            var booking = bookings.GetValueOrDefault(stay.ReservationId, FolioNightAuditText.Number(stay.ReservationId));
            var subject = $"{labels.GetValueOrDefault(stay.Id, ReservationNightAuditText.NoRoom)} (đơn {booking})";
            var actor = stay.UpdatedUser ?? stay.CreatedUser;
            var at = stay.UpdatedDate ?? stay.CreatedDate;
            var link = FolioNightAuditText.FolioLink(stay.ReservationId);
            foreach (var bill in owing.Where(x => x.FolioReservationRoomId == stay.Id).OrderBy(x => x.Page))
            {
                issues.Add(new NightAuditIssue(IssueBalance,
                    $"{subject} đã {stay.Status.ToDisplayName()} nhưng bill trang {FolioNightAuditText.Number(bill.Page)} của Folio còn số dư {FolioNightAuditText.Money(bill.Balance)}",
                    NightAuditIssueLevel.Block, $"Đơn {booking}", actor, at, link));
            }

            if (missing.TryGetValue(stay.Id, out var what))
            {
                issues.Add(new NightAuditIssue(IssueRoomFee, $"{subject} đã {stay.Status.ToDisplayName()} nhưng thiếu {what}",
                    NightAuditIssueLevel.Block, $"Đơn {booking}", actor, at, closed ? null : link));
            }
        }

        return NightAuditCheckResult.From(issues);
    }

    /// <summary>Phòng-đơn nhóm Cuối thuộc phạm vi NA-19 của một ngày.</summary>
    internal sealed record FinalStay(int Id, int ReservationId, EReservationRoomStatus Status, ERentalType RentalType, DateTime CheckInTime, DateTime CheckOutTime, DateTime? ActualCheckInTime,
        int? UpdatedUser, DateTime? UpdatedDate, int CreatedUser, DateTime CreatedDate);

    /// <summary>
    /// Hàm làm gì: phạm vi của NA-19 — phòng-đơn đã trả / huỷ / No-show trong ngày <paramref name="date"/>, hoặc có giao dịch ngày đó ở Folio của nó. MỘT định nghĩa cho kiểm Đóng ngày và «Việc hôm nay»
    /// của một đơn (VW-06 <see cref="IFolioBalanceView.GetUnsettledFinalBillsAsync"/>). Tham số: hai repository; ngày xét; đơn (trống = cả khách sạn); token huỷ. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="date">Ngày xét.</param>
    /// <param name="reservationId">Chỉ xét một đơn; trống = cả khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn thuộc phạm vi.</returns>
    internal static async Task<List<FinalStay>> ScopeAsync(ITransactionRepository transactions, IReservationRoomRepository stays, DateTime date, int? reservationId, CancellationToken ct)
    {
        var day = date.Date;
        var next = day.AddDays(1);
        var statusDay = DateOnly.FromDateTime(day);
        var folioIds = (await transactions.SearchAsync(
            predicate: x => (reservationId == null || x.ReservationId == reservationId) && x.DateSystem >= day && x.DateSystem < next && x.FolioReservationRoomId != null,
            select: x => x.FolioReservationRoomId!.Value, cancellationToken: ct)).Distinct().ToList();
        return (await stays.SearchAsync(
            predicate: x => (reservationId == null || x.ReservationId == reservationId) && FinalStatuses.Contains(x.Status) && (x.StatusDateSystem == statusDay || folioIds.Contains(x.Id)),
            select: x => new FinalStay(x.Id, x.ReservationId, x.Status, x.RentalType, x.CheckInTime, x.CheckOutTime, x.ActualCheckInTime, x.UpdatedUser, x.UpdatedDate, x.CreatedUser, x.CreatedDate),
            cancellationToken: ct)).ToList();
    }
}

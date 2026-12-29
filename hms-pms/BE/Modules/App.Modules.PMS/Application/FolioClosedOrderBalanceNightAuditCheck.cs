using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-07 <c>SO_DU_DON_KHAC_0</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-43; F-11-02 R-11-02-24; A-114 mục 2). Lớp MỚI của module Folio, dùng lại VW-22 <see cref="IFolioBalanceView.GetBillsAsync"/> (DC-16 của MOD-08,
/// KHÔNG viết lại). CHỈ ĐỌC. Đơn đã vào trạng thái CUỐI (Checkout / Cancel / NoShow) trong ngày D (đọc <c>StatusDateSystem</c> của phòng-đơn): mỗi bill khác 0 là một vướng.
/// Người thực hiện = người ghi giao dịch mới nhất của bill vướng (R-08-09-43) — VW-22 không trả nên đọc thêm một lần theo các đơn còn số dư.
/// </summary>
public sealed class FolioClosedOrderBalanceNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "SO_DU_DON_KHAC_0";

    private static readonly EReservationRoomStatus[] FinalStatuses = [EReservationRoomStatus.Checkout, EReservationRoomStatus.Cancel, EReservationRoomStatus.NoShow];

    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRepository _reservations;
    private readonly IFolioBalanceView _balances;
    private readonly IRoomRepository _catalog;
    private readonly ITransactionRepository _transactions;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, đơn, VW-06 / VW-22, phòng, giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="balances">VW-06 / VW-22.</param>
    /// <param name="catalog">Repository phòng (tên Folio theo mã phòng).</param>
    /// <param name="transactions">Repository giao dịch (người ghi gần nhất của bill).</param>
    public FolioClosedOrderBalanceNightAuditCheck(IReservationRoomRepository rooms, IReservationRepository reservations, IFolioBalanceView balances, IRoomRepository catalog,
        ITransactionRepository transactions)
    {
        _rooms = rooms;
        _reservations = reservations;
        _balances = balances;
        _catalog = catalog;
        _transactions = transactions;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-07", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-07 «Theo ngày» (R-11-06-15): đơn có StatusDateSystem = D — điều kiện đã đọc theo ngày, không cần nhánh riêng.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var orders = await ClosedOrdersAsync(_rooms, _reservations, context.BusinessDate, null, ct);
        if (orders.Count == 0)
            return NightAuditCheckResult.Pass();

        // VW-22 chỉ nhận tối đa 100 đơn mỗi lần — ngày đông đơn đóng phải chia lô, không thì kiểm hỏng (KIEM_TRA_LOI) và chặn đóng ngày.
        var issues = new List<NightAuditIssue>();
        var owing = (await FolioNightAuditText.BillsAsync(_balances, orders.Keys, ct)).Where(x => x.Balance != 0).ToList();
        if (owing.Count == 0)
            return NightAuditCheckResult.Pass();

        var owingIds = owing.Select(x => x.ReservationId).Distinct().ToList();
        var written = (await _transactions.SearchAsync(predicate: x => owingIds.Contains(x.ReservationId),
                select: x => new { x.Id, x.ReservationId, x.FolioReservationRoomId, x.Page, x.CreatedUser, x.CreatedDate }, cancellationToken: ct))
            .GroupBy(x => (x.ReservationId, x.FolioReservationRoomId, x.Page))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).Last());
        var labels = await FolioNightAuditText.StayLabelsAsync(_rooms, _catalog, owing.Where(x => x.FolioReservationRoomId != null).Select(x => x.FolioReservationRoomId!.Value).ToList(), ct);
        foreach (var bill in owing)
        {
            var booking = orders.GetValueOrDefault(bill.ReservationId, bill.ReservationId.ToString(CultureInfo.InvariantCulture));
            var last = written.GetValueOrDefault((bill.ReservationId, bill.FolioReservationRoomId, bill.Page));
            issues.Add(new NightAuditIssue(IssueCode,
                $"Đơn {booking} đã đóng nhưng bill trang {bill.Page.ToString(CultureInfo.InvariantCulture)} của {FolioNightAuditText.FolioLabel(bill.FolioReservationRoomId, labels)} còn số dư {FolioNightAuditText.Money(bill.Balance)}",
                NightAuditIssueLevel.Block, $"Đơn {booking}", last?.CreatedUser, last?.CreatedDate, FolioNightAuditText.FolioLink(bill.ReservationId)));
        }

        return NightAuditCheckResult.From(issues);
    }

    /// <summary>
    /// Hàm làm gì: phạm vi của NA-07 — đơn đã đóng (mọi phòng đã trả / huỷ / No-show) mà có phòng đóng trong ngày <paramref name="date"/>. MỘT định nghĩa cho kiểm Đóng ngày và «Việc hôm nay» của một đơn
    /// (VW-06 <see cref="IFolioBalanceView.GetUnsettledFinalBillsAsync"/>). Tham số: hai repository; ngày xét; đơn (trống = cả khách sạn); token huỷ. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="date">Ngày xét.</param>
    /// <param name="reservationId">Chỉ xét một đơn; trống = cả khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id đơn → mã đặt phòng.</returns>
    internal static async Task<Dictionary<int, string>> ClosedOrdersAsync(IReservationRoomRepository rooms, IReservationRepository reservations, DateTime date, int? reservationId, CancellationToken ct)
    {
        var day = DateOnly.FromDateTime(date.Date);
        var touched = (await rooms.SearchAsync(predicate: x => (reservationId == null || x.ReservationId == reservationId) && x.StatusDateSystem == day && FinalStatuses.Contains(x.Status),
            select: x => x.ReservationId, cancellationToken: ct)).Distinct().ToList();
        if (touched.Count == 0)
            return [];
        return (await reservations.SearchAsync(predicate: x => touched.Contains(x.Id) && FinalStatuses.Contains(x.Status), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.BookingReference);
    }
}

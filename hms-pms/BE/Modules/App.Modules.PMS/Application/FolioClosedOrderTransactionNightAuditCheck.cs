using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-20 <c>SO_DU_DON_KHAC_0</c> (Cảnh báo cần lý do) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-57). CHỈ ĐỌC. Mở rộng NA-07 cho đơn đã ở trạng thái cuối TỪ TRƯỚC D
/// (không phòng nào đổi trạng thái từ ngày D trở đi — đơn đổi trong D thuộc NA-07, không đếm lại) mà có giao dịch ngày D: tổng của đơn khác 0 HOẶC một bill khác 0 (hai phép kiểm độc lập).
/// </summary>
public sealed class FolioClosedOrderTransactionNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng (cùng mã với NA-07, khác mã kiểm và mức).</summary>
    public const string IssueCode = "SO_DU_DON_KHAC_0";

    private static readonly EReservationRoomStatus[] FinalStatuses = [EReservationRoomStatus.Checkout, EReservationRoomStatus.Cancel, EReservationRoomStatus.NoShow];

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomRepository _stays;
    private readonly IReservationRepository _reservations;
    private readonly IFolioBalanceView _balances;
    private readonly IRoomRepository _catalog;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, phòng-đơn, đơn; VW-06 / VW-22; phòng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="balances">VW-06 / VW-22.</param>
    /// <param name="catalog">Repository phòng (tên Folio theo mã phòng).</param>
    public FolioClosedOrderTransactionNightAuditCheck(ITransactionRepository transactions, IReservationRoomRepository stays, IReservationRepository reservations, IFolioBalanceView balances,
        IRoomRepository catalog)
    {
        _transactions = transactions;
        _stays = stays;
        _reservations = reservations;
        _balances = balances;
        _catalog = catalog;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-20", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-20 «Theo ngày» — phạm vi đọc theo ngày D (số dư là số dư hiện tại).</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var statusDay = DateOnly.FromDateTime(day);
        var rows = (await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next,
            select: x => new { x.Id, x.ReservationId, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct)).ToList();
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var touched = rows.Select(x => x.ReservationId).Distinct().ToList();
        var orders = (await _reservations.SearchAsync(predicate: x => touched.Contains(x.Id) && FinalStatuses.Contains(x.Status), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.BookingReference);
        if (orders.Count == 0)
            return NightAuditCheckResult.Pass();

        var candidates = orders.Keys.ToList();
        var changedSince = (await _stays.SearchAsync(predicate: x => candidates.Contains(x.ReservationId) && x.StatusDateSystem >= statusDay, select: x => x.ReservationId, cancellationToken: ct)).ToHashSet();
        var old = candidates.Where(x => !changedSince.Contains(x)).ToList();
        if (old.Count == 0)
            return NightAuditCheckResult.Pass();

        var totals = await _balances.GetOrderBalancesAsync(old, ct);
        var bills = (await FolioNightAuditText.BillsAsync(_balances, old, ct)).Where(x => x.Balance != 0).ToLookup(x => x.ReservationId);
        var dayText = NightAuditRules.Day(day);
        var labels = await FolioNightAuditText.StayLabelsAsync(_stays, _catalog,
            bills.SelectMany(x => x).Where(x => x.FolioReservationRoomId != null).Select(x => x.FolioReservationRoomId!.Value).ToList(), ct);
        var issues = new List<NightAuditIssue>();
        foreach (var id in old.Order())
        {
            var total = totals.GetValueOrDefault(id);
            var bill = bills[id].OrderBy(x => x.FolioReservationRoomId ?? int.MinValue).ThenBy(x => x.Page).FirstOrDefault();
            if (total == 0 && bill is null)
                continue;

            // Tổng đơn lệch ⇒ nêu tổng; tổng 0 mà một bill lệch (lệch chéo giữa hai bill) ⇒ nêu bill đầu tiên.
            var amount = total != 0
                ? FolioNightAuditText.Money(total)
                : $"{FolioNightAuditText.Money(bill!.Balance)} ở {FolioNightAuditText.FolioLabel(bill.FolioReservationRoomId, labels)}, trang {FolioNightAuditText.Number(bill.Page)}";
            var last = rows.Where(x => x.ReservationId == id).OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).Last();
            var booking = orders[id];
            issues.Add(new NightAuditIssue(IssueCode, $"Đơn {booking} đã đóng từ trước nhưng có giao dịch ngày {dayText} và còn số dư {amount}",
                NightAuditIssueLevel.ReasonWarning, $"Đơn {booking}", last.CreatedUser, last.CreatedDate, FolioNightAuditText.FolioLink(id)));
        }

        return NightAuditCheckResult.From(issues);
    }
}

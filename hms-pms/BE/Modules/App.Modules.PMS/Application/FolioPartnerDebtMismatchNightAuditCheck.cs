using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-23 <c>CONG_NO_DOI_TAC_LECH</c> (Cảnh báo) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-61). CHỈ ĐỌC. Ba điểm lệch của công nợ đối tác trong ngày D:
/// (a) phiếu thu còn hiệu lực (chưa bị đảo) ghi ngày D có tổng phân bổ lớn hơn số tiền phiếu; (b) khoản công nợ được phiếu đó phân bổ mà tổng phân bổ của MỌI phiếu còn hiệu lực lớn hơn số tiền
/// khoản công nợ; (c) giao dịch ghi công nợ ngày D của đơn mang đối tác mặc định (khách lẻ không phải đối tác công nợ).
/// </summary>
public sealed class FolioPartnerDebtMismatchNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "CONG_NO_DOI_TAC_LECH";

    private const string ReceiptLink = "/main/partner-receipt";
    private const byte ReferentCreateCancel = 1;
    private const byte ReferentEdit = 2;
    private const byte NaturePayment = 1;
    private const byte KindReceivable = 3;

    private readonly ITransactionRepository _transactions;
    private readonly IPartnerReceiptRepository _receipts;
    private readonly IPartnerReceiptAllocationRepository _allocations;
    private readonly IPartnerRepository _partners;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, phiếu thu, phân bổ, đối tác, đơn (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="receipts">Repository phiếu thu.</param>
    /// <param name="allocations">Repository dòng phân bổ.</param>
    /// <param name="partners">Repository đối tác.</param>
    /// <param name="reservations">Repository đơn.</param>
    public FolioPartnerDebtMismatchNightAuditCheck(ITransactionRepository transactions, IPartnerReceiptRepository receipts, IPartnerReceiptAllocationRepository allocations, IPartnerRepository partners,
        IReservationRepository reservations)
    {
        _transactions = transactions;
        _receipts = receipts;
        _allocations = allocations;
        _partners = partners;
        _reservations = reservations;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-23", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-23 «Theo ngày» — phiếu thu và khoản công nợ ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var found = new List<Finding>();
        await AddAllocationFindingsAsync(day, next, found, ct);
        await AddDefaultPartnerFindingsAsync(day, next, found, ct);
        if (found.Count == 0)
            return NightAuditCheckResult.Pass();

        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, found.Where(x => x.ReservationId is not null).Select(x => x.ReservationId!.Value), ct);
        var tail = $"Có {FolioNightAuditText.Number(found.Count)} điểm lệch công nợ đối tác ngày {NightAuditRules.Day(day)}";
        return NightAuditCheckResult.From(found.Select(x =>
        {
            if (x.ReservationId is not { } reservationId)
                return new NightAuditIssue(IssueCode, $"{x.Detail}. {tail}", NightAuditIssueLevel.Warning, null, x.ActorUser, x.ActedAt, ReceiptLink);

            var booking = bookings.GetValueOrDefault(reservationId, FolioNightAuditText.Number(reservationId));
            return new NightAuditIssue(IssueCode, $"{x.Detail} (đơn {booking}). {tail}", NightAuditIssueLevel.Warning, $"Đơn {booking}", x.ActorUser, x.ActedAt,
                FolioNightAuditText.FolioLink(reservationId));
        }));
    }

    /// <summary>Hàm làm gì: điểm (a) và (b) — phân bổ vượt phiếu / vượt khoản công nợ. Tham số: khoảng ngày D, nơi nhận kết quả, token. Trả về: không. Tác dụng phụ: chỉ đọc CSDL.</summary>
    /// <param name="day">Đầu ngày D.</param>
    /// <param name="next">Đầu ngày D+1.</param>
    /// <param name="found">Danh sách nhận điểm lệch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task AddAllocationFindingsAsync(DateTime day, DateTime next, List<Finding> found, CancellationToken ct)
    {
        var receipts = (await _receipts.SearchAsync(predicate: x => x.DateSystem >= day && x.DateSystem < next && x.Kind == PartnerReceiptRules.KindReceipt,
            select: x => new { x.Id, x.Amount, x.CreatedUser, x.CreatedDate }, cancellationToken: ct)).ToList();
        if (receipts.Count == 0)
            return;

        var reversed = await ReversedAsync(receipts.Select(x => x.Id).ToList(), ct);
        var active = receipts.Where(x => !reversed.Contains(x.Id)).OrderBy(x => x.Id).ToList();
        if (active.Count == 0)
            return;

        var activeIds = active.Select(x => x.Id).ToList();
        var own = (await _allocations.SearchAsync(predicate: x => activeIds.Contains(x.PartnerReceiptId),
            select: x => new { x.PartnerReceiptId, x.TransactionId, x.Amount }, cancellationToken: ct)).ToList();

        var byReceipt = own.GroupBy(x => x.PartnerReceiptId).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
        foreach (var receipt in active)
        {
            var allocated = byReceipt.GetValueOrDefault(receipt.Id);
            if (allocated > receipt.Amount)
                found.Add(new Finding(null,
                    $"Phiếu thu công nợ {FolioNightAuditText.Number(receipt.Id)} số tiền {FolioNightAuditText.Money(receipt.Amount)} nhưng đã phân bổ {FolioNightAuditText.Money(allocated)}",
                    receipt.CreatedUser, receipt.CreatedDate));
        }

        var transactionIds = own.Select(x => x.TransactionId).Distinct().ToList();
        if (transactionIds.Count == 0)
            return;

        // (b): cộng phân bổ của MỌI phiếu còn hiệu lực (mọi ngày) vào từng khoản công nợ.
        var all = (await _allocations.SearchAsync(predicate: x => transactionIds.Contains(x.TransactionId),
            select: x => new { x.PartnerReceiptId, x.TransactionId, x.Amount }, cancellationToken: ct)).ToList();
        var allReceiptIds = all.Select(x => x.PartnerReceiptId).Distinct().ToList();
        var live = (await _receipts.SearchAsync(predicate: x => allReceiptIds.Contains(x.Id) && x.Kind == PartnerReceiptRules.KindReceipt, select: x => x.Id, cancellationToken: ct)).ToHashSet();
        live.ExceptWith(await ReversedAsync(allReceiptIds, ct));

        var totals = all.Where(x => live.Contains(x.PartnerReceiptId)).GroupBy(x => x.TransactionId).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
        var debts = (await _transactions.SearchAsync(predicate: x => transactionIds.Contains(x.Id),
            select: x => new { x.Id, x.ReservationId, x.Total, x.CreatedUser, x.CreatedDate }, cancellationToken: ct)).OrderBy(x => x.Id);
        foreach (var debt in debts)
        {
            var allocated = totals.GetValueOrDefault(debt.Id);
            if (allocated > Math.Abs(debt.Total))
                found.Add(new Finding(debt.ReservationId,
                    $"Khoản công nợ giao dịch {FolioNightAuditText.Number(debt.Id)} số tiền {FolioNightAuditText.Money(Math.Abs(debt.Total))} nhưng đã được phân bổ {FolioNightAuditText.Money(allocated)}",
                    debt.CreatedUser, debt.CreatedDate));
        }
    }

    /// <summary>Hàm làm gì: điểm (c) — giao dịch ghi công nợ ngày D của đơn mang đối tác mặc định. Tham số: khoảng ngày D, nơi nhận kết quả, token. Trả về: không. Tác dụng phụ: chỉ đọc CSDL.</summary>
    /// <param name="day">Đầu ngày D.</param>
    /// <param name="next">Đầu ngày D+1.</param>
    /// <param name="found">Danh sách nhận điểm lệch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task AddDefaultPartnerFindingsAsync(DateTime day, DateTime next, List<Finding> found, CancellationToken ct)
    {
        var debts = (await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next && x.Nature == NaturePayment && x.PaymentKind == KindReceivable
                            && x.Page != FolioRules.CancelledPage && (x.ReferentType == null || (x.ReferentType != ReferentCreateCancel && x.ReferentType != ReferentEdit)),
            select: x => new { x.Id, x.ReservationId, x.Total, x.CreatedUser, x.CreatedDate }, cancellationToken: ct)).ToList();
        if (debts.Count == 0)
            return;

        var defaults = (await _partners.SearchAsync(predicate: x => x.IsDefault, select: x => x.Id, cancellationToken: ct)).ToList();
        if (defaults.Count == 0)
            return;

        var reservationIds = debts.Select(x => x.ReservationId).Distinct().ToList();
        var retail = (await _reservations.SearchAsync(predicate: x => reservationIds.Contains(x.Id) && defaults.Contains(x.PartnerId), select: x => x.Id, cancellationToken: ct)).ToHashSet();
        foreach (var debt in debts.Where(x => retail.Contains(x.ReservationId)).OrderBy(x => x.Id))
        {
            found.Add(new Finding(debt.ReservationId,
                $"Giao dịch {FolioNightAuditText.Number(debt.Id)} ghi công nợ {FolioNightAuditText.Money(Math.Abs(debt.Total))} cho đơn dùng đối tác mặc định",
                debt.CreatedUser, debt.CreatedDate));
        }
    }

    /// <summary>Hàm làm gì: trong một tập phiếu, các phiếu đã bị đảo. Tham số: Id phiếu, token. Trả về: tập Id đã bị đảo. Tác dụng phụ: một lần đọc CSDL.</summary>
    /// <param name="ids">Id phiếu thu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task<HashSet<int>> ReversedAsync(List<int> ids, CancellationToken ct)
        => (await _receipts.SearchAsync(predicate: x => x.ReversesReceiptId != null && ids.Contains(x.ReversesReceiptId.Value), select: x => x.ReversesReceiptId!.Value, cancellationToken: ct)).ToHashSet();

    private sealed record Finding(int? ReservationId, string Detail, int ActorUser, DateTime ActedAt);
}

using System.Globalization;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-21 phần sổ cái và phiếu thu <c>GHI_SAI_NGAY</c> (Cảnh báo cần lý do) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-58, 59; phần kho là cặp MOD-12). CHỈ ĐỌC.
/// (a) giao dịch / phiếu thu mang ngày LỚN HƠN D — trừ dòng trang 100, dòng đảo dấu, phiếu đảo và phiếu gốc đã bị đảo; (b) mang ngày NHỎ HƠN D mà ghi SAU lần đóng ngày gần nhất (ghi lùi).
/// <para>Rà soát (R-11-06-15): ngày D đã qua ⇒ bỏ (a); (b) là dòng MANG NGÀY D ghi sau dòng đóng của D.</para>
/// <para>[AI-PROPOSED] Dòng của lệnh «Chia cho các phòng» (<c>PostMode</c> 2) cố ý mang ngày của phiếu gốc và tổng bằng 0 ⇒ không phải ghi sai ngày.</para>
/// </summary>
public sealed class FolioWrongDateNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "GHI_SAI_NGAY";

    private const byte ReferentCreateCancel = 1;
    private const byte ReceiptOriginal = 0;

    private readonly ITransactionRepository _transactions;
    private readonly IPartnerReceiptRepository _receipts;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, phiếu thu công nợ, đơn (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="receipts">Repository phiếu thu.</param>
    /// <param name="reservations">Repository đơn.</param>
    public FolioWrongDateNightAuditCheck(ITransactionRepository transactions, IPartnerReceiptRepository receipts, IReservationRepository reservations)
    {
        _transactions = transactions;
        _receipts = receipts;
        _reservations = reservations;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-21", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-15): chế độ Scan chỉ xét phần (b) theo dòng đóng của ngày D (<see cref="NightAuditCheckContext.LatestOpenClose"/>).</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var scan = context.Mode == NightAuditCheckMode.Scan;
        var closedAt = scan ? context.LatestOpenClose?.CreatedDate : context.LastCloseAt;
        if (scan && closedAt is null)
            return NightAuditCheckResult.Pass();   // ngày chưa đóng ⇒ không có gì «ghi sau khi đóng»

        // (a) — chỉ Đóng ngày: ngày tương lai.
        var future = scan
            ? []
            : (await _transactions.SearchAsync(
                predicate: x => x.DateSystem >= next && x.Page != FolioRules.CancelledPage && (x.ReferentType == null || x.ReferentType != ReferentCreateCancel)
                                && (x.PostMode == null || x.PostMode != FolioRules.PostModeSplit),
                select: x => new TransactionRow(x.Id, x.ReservationId, x.DateSystem, x.CreatedUser, x.CreatedDate), cancellationToken: ct)).ToList();

        // (b) — ghi lùi sau đóng; Rà soát: dòng của chính ngày D.
        List<TransactionRow> late = [];
        if (closedAt is { } after)
        {
            var from = scan ? day : DateTime.MinValue;
            var to = scan ? next : day;
            late = (await _transactions.SearchAsync(
                predicate: x => x.DateSystem >= from && x.DateSystem < to && x.CreatedDate > after && (x.PostMode == null || x.PostMode != FolioRules.PostModeSplit),
                select: x => new TransactionRow(x.Id, x.ReservationId, x.DateSystem, x.CreatedUser, x.CreatedDate), cancellationToken: ct)).ToList();
        }

        var futureReceipts = scan
            ? []
            : (await _receipts.SearchAsync(predicate: x => x.DateSystem >= next && x.Kind == ReceiptOriginal,
                select: x => new ReceiptRow(x.Id, x.DateSystem, x.CreatedUser, x.CreatedDate), cancellationToken: ct)).ToList();
        if (futureReceipts.Count > 0)
        {
            var ids = futureReceipts.Select(x => x.Id).ToList();
            var reversed = (await _receipts.SearchAsync(predicate: x => x.ReversesReceiptId != null && ids.Contains(x.ReversesReceiptId.Value), select: x => x.ReversesReceiptId!.Value, cancellationToken: ct)).ToHashSet();
            futureReceipts = futureReceipts.Where(x => !reversed.Contains(x.Id)).ToList();
        }

        List<ReceiptRow> lateReceipts = [];
        if (closedAt is { } receiptAfter)
        {
            var from = scan ? day : DateTime.MinValue;
            var to = scan ? next : day;
            lateReceipts = (await _receipts.SearchAsync(predicate: x => x.DateSystem >= from && x.DateSystem < to && x.CreatedDate > receiptAfter,
                select: x => new ReceiptRow(x.Id, x.DateSystem, x.CreatedUser, x.CreatedDate), cancellationToken: ct)).ToList();
        }

        var count = future.Count + late.Count + futureReceipts.Count + lateReceipts.Count;
        if (count == 0)
            return NightAuditCheckResult.Pass();

        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, future.Concat(late).Select(x => x.ReservationId), ct);
        var total = FolioNightAuditText.Number(count);
        var dayText = NightAuditRules.Day(day);
        var tail = $"Có {total} bản ghi mang ngày sai ngày {dayText}";

        NightAuditIssue Issue(string message, string group, int user, DateTime created, string link)
            => new(IssueCode, $"{message}. {tail}", NightAuditIssueLevel.ReasonWarning, group, user, created, link);

        NightAuditIssue OfTransaction(TransactionRow x, string why)
        {
            var booking = bookings.GetValueOrDefault(x.ReservationId, FolioNightAuditText.Number(x.ReservationId));
            return Issue($"Giao dịch {FolioNightAuditText.Number(x.Id)} của đơn {booking} mang ngày {NightAuditRules.Day(x.DateSystem)}{why}", $"Đơn {booking}", x.CreatedUser, x.CreatedDate,
                FolioNightAuditText.FolioLink(x.ReservationId));
        }

        // Phiếu thu không thuộc đơn nào ⇒ không gắn GroupKey; sửa ở màn Công nợ đối tác (FixLink).
        NightAuditIssue OfReceipt(ReceiptRow x, string why)
            => new(IssueCode, $"Phiếu thu công nợ {FolioNightAuditText.Number(x.Id)} mang ngày {NightAuditRules.Day(x.DateSystem)}{why}. {tail}", NightAuditIssueLevel.ReasonWarning, null, x.CreatedUser,
                x.CreatedDate, "/main/partner-receipt");

        var writtenLate = (DateTime created) => $" nhưng ghi lúc {created.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}, sau khi đã đóng ngày";
        var issues = future.OrderBy(x => x.Id).Select(x => OfTransaction(x, $", lớn hơn ngày {dayText}"))
            .Concat(late.OrderBy(x => x.Id).Select(x => OfTransaction(x, writtenLate(x.CreatedDate))))
            .Concat(futureReceipts.OrderBy(x => x.Id).Select(x => OfReceipt(x, $", lớn hơn ngày {dayText}")))
            .Concat(lateReceipts.OrderBy(x => x.Id).Select(x => OfReceipt(x, writtenLate(x.CreatedDate))));
        return NightAuditCheckResult.From(issues);
    }

    private sealed record TransactionRow(int Id, int ReservationId, DateTime DateSystem, int CreatedUser, DateTime CreatedDate);

    private sealed record ReceiptRow(int Id, DateTime DateSystem, int CreatedUser, DateTime CreatedDate);
}

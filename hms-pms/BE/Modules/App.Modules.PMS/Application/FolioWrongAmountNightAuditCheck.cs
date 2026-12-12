using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-16 <c>GIAO_DICH_SAI_SO</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-49…52). CHỈ ĐỌC. Giao dịch <c>DateSystem</c> = D sai một trong ba điểm:
/// (a) <c>Total</c> khác <c>TotalFirstTax + TotalService + TotalTax</c>; (b) sai dấu theo DC-09 — doanh thu, hoàn tiền và dòng đảo dấu / điều chỉnh của thanh toán, cọc, công nợ KHÔNG âm,
/// còn thanh toán, cọc, công nợ và dòng đảo dấu của hoàn tiền KHÔNG dương; (c) số lượng 0.
/// <para>Miễn kiểm dấu: cả cặp đã huỷ (hoặc đã chia) ở trang 100; doanh thu âm của dòng điều chỉnh, đền bù (<c>COMPENSATION</c>) và giảm giá toàn đơn (<c>IsDiscountTrans</c>).</para>
/// <para>Lối sửa: chỉ lỗi DẤU huỷ được ở màn Folio; lỗi số học / số lượng 0 không sửa được bằng giao diện ⇒ «Cần hỗ trợ kỹ thuật» (R-08-09-52).</para>
/// </summary>
public sealed class FolioWrongAmountNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "GIAO_DICH_SAI_SO";

    private const byte NatureRevenue = 0;
    private const byte PaymentKindRefund = 2;
    private const byte ReferentCreateCancel = 1;
    private const byte ReferentEdit = 2;

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, đơn (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="reservations">Repository đơn.</param>
    public FolioWrongAmountNightAuditCheck(ITransactionRepository transactions, IReservationRepository reservations)
    {
        _transactions = transactions;
        _reservations = reservations;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-16", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-16 «Theo ngày» — điều kiện đọc theo ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        // Một lần đọc sổ của MỘT ngày; xét điều kiện ở bộ nhớ (so sánh tiền có dấu + cặp huỷ).
        var rows = (await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next,
            select: x => new
            {
                x.Id, x.ReservationId, x.Page, x.Nature, x.PaymentKind, x.ReferentType, x.ReferentId, x.BindingCode, x.IsDiscountTrans, x.Quantity, x.Total, x.TotalFirstTax, x.TotalService, x.TotalTax,
                x.CreatedUser, x.CreatedDate,
            },
            cancellationToken: ct)).ToList();
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var reversedRoots = rows.Where(x => x.ReferentType == ReferentCreateCancel && x.ReferentId != null).Select(x => x.ReferentId!.Value).ToHashSet();
        var wrong = rows.Select(x =>
        {
            var reasons = new List<string>(3);
            var arithmetic = x.Total != x.TotalFirstTax + x.TotalService + x.TotalTax;
            if (arithmetic)
                reasons.Add($"tổng {FolioNightAuditText.Money(x.Total)} khác tiền trước thuế + phí + thuế {FolioNightAuditText.Money(x.TotalFirstTax + x.TotalService + x.TotalTax)}");
            var zero = x.Quantity == 0;
            if (zero)
                reasons.Add("số lượng bằng 0");
            var cancelledPair = x.Page == FolioRules.CancelledPage && (x.ReferentType is ReferentCreateCancel or FolioRules.ReferentSplit || reversedRoots.Contains(x.Id));
            var counter = x.ReferentType is ReferentCreateCancel or ReferentEdit;
            var exemptRevenue = counter || x.BindingCode == FolioRules.BindingCompensation || x.IsDiscountTrans;
            var badSign = !cancelledPair && (x.Nature == NatureRevenue
                ? x.Total < 0 && !exemptRevenue
                : (x.PaymentKind == PaymentKindRefund) != counter ? x.Total < 0 : x.Total > 0);
            if (badSign)
                reasons.Add($"số tiền {FolioNightAuditText.Money(x.Total)} sai dấu");
            return (Row: x, Reasons: reasons, NeedsSupport: arithmetic || zero);
        }).Where(x => x.Reasons.Count > 0).OrderBy(x => x.Row.ReservationId).ThenBy(x => x.Row.Id).ToList();
        if (wrong.Count == 0)
            return NightAuditCheckResult.Pass();

        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, wrong.Select(x => x.Row.ReservationId), ct);
        var total = FolioNightAuditText.Number(wrong.Count);
        var dayText = NightAuditRules.Day(day);
        var issues = wrong.Select(x =>
        {
            var booking = bookings.GetValueOrDefault(x.Row.ReservationId, FolioNightAuditText.Number(x.Row.ReservationId));
            var id = FolioNightAuditText.Number(x.Row.Id);
            var support = x.NeedsSupport ? " Cần hỗ trợ kỹ thuật." : string.Empty;
            return new NightAuditIssue(IssueCode,
                $"Giao dịch {id} của đơn {booking}: {string.Join("; ", x.Reasons)}. Có {total} giao dịch sai số học, sai dấu hoặc số lượng 0 ngày {dayText}.{support}",
                NightAuditIssueLevel.Block, x.NeedsSupport ? $"Giao dịch {id}" : $"Đơn {booking}", x.Row.CreatedUser, x.Row.CreatedDate,
                x.NeedsSupport ? null : FolioNightAuditText.FolioLink(x.Row.ReservationId));
        });
        return NightAuditCheckResult.From(issues);
    }
}

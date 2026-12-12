using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-18 <c>THAM_CHIEU_CHEO</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-54). CHỈ ĐỌC, mỗi loại đối tượng MỘT lần đọc theo danh sách Id.
/// Giao dịch ngày D (hoặc dòng chi tiết của nó) trỏ tới đơn / dịch vụ / ca / sản phẩm không thuộc khách sạn, hoặc tới phòng-đơn của đơn khác.
/// <para>[AI-PROPOSED, theo decisions Shift #25] Mọi repository đều hẹp theo khách sạn ⇒ «khác khách sạn» và «không còn» cùng nghĩa là KHÔNG THẤY trong khách sạn đang chọn — không đọc chéo khách sạn.</para>
/// Không có lối sửa trong ứng dụng ⇒ «Cần hỗ trợ kỹ thuật».
/// </summary>
public sealed class FolioCrossReferenceNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "THAM_CHIEU_CHEO";

    private readonly ITransactionRepository _transactions;
    private readonly ITransactionItemRepository _items;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _stays;
    private readonly IServiceRepository _services;
    private readonly IProductRepository _products;
    private readonly IShiftRepository _shifts;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, dòng chi tiết, đơn, phòng-đơn, dịch vụ, sản phẩm, ca (đều hẹp theo khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="items">Repository dòng chi tiết.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="services">Repository dịch vụ.</param>
    /// <param name="products">Repository sản phẩm.</param>
    /// <param name="shifts">Repository ca.</param>
    public FolioCrossReferenceNightAuditCheck(ITransactionRepository transactions, ITransactionItemRepository items, IReservationRepository reservations, IReservationRoomRepository stays,
        IServiceRepository services, IProductRepository products, IShiftRepository shifts)
    {
        _transactions = transactions;
        _items = items;
        _reservations = reservations;
        _stays = stays;
        _services = services;
        _products = products;
        _shifts = shifts;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-18", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-18 «Theo ngày» — điều kiện đọc theo ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var rows = (await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next,
            select: x => new { x.Id, x.ReservationId, x.UseReservationRoomId, x.FolioReservationRoomId, x.ServiceId, x.ShiftId, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct)).ToList();
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var reservationIds = rows.Select(x => x.ReservationId).Distinct().ToList();
        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, reservationIds, ct);
        var serviceIds = rows.Select(x => x.ServiceId).Distinct().ToList();
        var services = (await _services.SearchAsync(predicate: x => serviceIds.Contains(x.Id), select: x => x.Id, cancellationToken: ct)).ToHashSet();
        var stayIds = rows.SelectMany(x => new[] { x.UseReservationRoomId, x.FolioReservationRoomId }).Where(x => x != null).Select(x => x!.Value).Distinct().ToList();
        var stayOrders = stayIds.Count == 0
            ? []
            : (await _stays.SearchAsync(predicate: x => stayIds.Contains(x.Id), select: x => new { x.Id, x.ReservationId }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.ReservationId);
        var shiftIds = rows.Where(x => x.ShiftId != null).Select(x => x.ShiftId!.Value).Distinct().ToList();
        var shifts = shiftIds.Count == 0 ? [] : (await _shifts.SearchAsync(predicate: x => shiftIds.Contains(x.Id), select: x => x.Id, cancellationToken: ct)).ToHashSet();

        var transactionIds = rows.Select(x => x.Id).ToList();
        var items = (await _items.SearchAsync(predicate: x => transactionIds.Contains(x.TransactionId), select: x => new { x.TransactionId, x.ProductId }, cancellationToken: ct)).ToList();
        var productIds = items.Select(x => x.ProductId).Distinct().ToList();
        var products = productIds.Count == 0 ? [] : (await _products.SearchAsync(predicate: x => productIds.Contains(x.Id), select: x => x.Id, cancellationToken: ct)).ToHashSet();
        var strayItems = items.Where(x => !products.Contains(x.ProductId)).Select(x => x.TransactionId).ToHashSet();

        bool Foreign(int? stayId, int reservationId) => stayId is { } id && (!stayOrders.TryGetValue(id, out var owner) || owner != reservationId);
        var wrong = rows.Select(x =>
        {
            var reasons = new List<string>();
            if (!bookings.ContainsKey(x.ReservationId))
                reasons.Add("đơn không thuộc khách sạn");
            if (!services.Contains(x.ServiceId))
                reasons.Add("dịch vụ không thuộc khách sạn");
            if (x.ShiftId is { } shiftId && !shifts.Contains(shiftId))
                reasons.Add("ca không thuộc khách sạn");
            if (Foreign(x.UseReservationRoomId, x.ReservationId))
                reasons.Add("phòng phát sinh thuộc đơn khác");
            if (Foreign(x.FolioReservationRoomId, x.ReservationId))
                reasons.Add("Folio thuộc đơn khác");
            if (strayItems.Contains(x.Id))
                reasons.Add("dòng chi tiết có sản phẩm không thuộc khách sạn");
            return (Row: x, Reasons: reasons);
        }).Where(x => x.Reasons.Count > 0).OrderBy(x => x.Row.Id).ToList();
        if (wrong.Count == 0)
            return NightAuditCheckResult.Pass();

        var total = FolioNightAuditText.Number(wrong.Count);
        var dayText = NightAuditRules.Day(day);
        var issues = wrong.Select(x =>
        {
            var id = FolioNightAuditText.Number(x.Row.Id);
            var booking = bookings.GetValueOrDefault(x.Row.ReservationId, FolioNightAuditText.Number(x.Row.ReservationId));
            return new NightAuditIssue(IssueCode,
                $"Giao dịch {id} của đơn {booking}: {string.Join("; ", x.Reasons)}. Có {total} giao dịch trỏ chéo ngày {dayText}. Cần hỗ trợ kỹ thuật.",
                NightAuditIssueLevel.Block, $"Giao dịch {id}", x.Row.CreatedUser, x.Row.CreatedDate);
        });
        return NightAuditCheckResult.From(issues);
    }
}

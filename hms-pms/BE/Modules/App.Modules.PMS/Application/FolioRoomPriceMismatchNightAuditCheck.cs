using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-22 <c>TIEN_PHONG_LECH_GIA_CHOT</c> (Cảnh báo) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-60). CHỈ ĐỌC, không tự sửa. Dòng tiền phòng theo ngày của ngày D ghi theo luồng bình thường
/// (không trang 100, không <c>PostMode</c>, không <c>ReferentType</c>) và không chiết khấu mà số tiền khác giá đã chốt cho ngày đó (giá đã gồm thuế ⇒ so tổng; chưa gồm ⇒ so tiền trước thuế).
/// Đêm không có dòng giá chốt hiệu lực ⇒ không so được, bỏ qua.
/// <para>
/// [Rule] Cờ NET của phép so = cờ lúc GHI tiền phòng (<c>FolioService.RoomCharge</c>: <c>lineNet ?? service.IsNET</c>, R-08-06-12; CR-14 «<c>ReservationRoomPrice.IsNET</c> trống = theo IsNET của dịch vụ ROOM_DAY»):
/// dòng giá có cờ ⇒ dùng cờ đó; dòng giá TRỐNG ⇒ dùng cờ <c>Transaction.IsNET</c> đã ghi cùng dòng tiền phòng (chính là <c>service.IsNET</c> lúc ghi — không tra lại cấu hình hiện tại để cấu hình đổi sau không báo lệch giả).
/// </para>
/// </summary>
public sealed class FolioRoomPriceMismatchNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "TIEN_PHONG_LECH_GIA_CHOT";

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, giá chốt theo ngày, đơn (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="prices">Repository giá chốt.</param>
    /// <param name="reservations">Repository đơn.</param>
    public FolioRoomPriceMismatchNightAuditCheck(ITransactionRepository transactions, IReservationRoomPriceRepository prices, IReservationRepository reservations)
    {
        _transactions = transactions;
        _prices = prices;
        _reservations = reservations;
    }

    /// <summary>Hàm làm gì: cờ NET quyết cách so (cùng quy tắc lúc ghi tiền phòng). Tham số: cờ của dòng giá chốt (null = trống), cờ NET đã ghi ở dòng tiền phòng. Trả về: giá đã gồm thuế phí hay chưa. Tác dụng phụ: không.</summary>
    /// <param name="priceNet">Cờ NET của dòng giá chốt (<c>null</c> = theo dịch vụ ROOM_DAY, CR-14).</param>
    /// <param name="recordedNet">Cờ NET đã ghi ở giao dịch tiền phòng (kết quả <c>lineNet ?? service.IsNET</c> lúc ghi).</param>
    /// <returns><c>true</c> khi so tổng; <c>false</c> khi so tiền trước thuế.</returns>
    public static bool EffectiveNet(bool? priceNet, bool recordedNet) => priceNet ?? recordedNet;

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-22", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-22 «Theo ngày» — đọc theo ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var rows = (await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next && x.Page != FolioRules.CancelledPage && x.BindingCode == FolioRules.BindingRoomDay
                            && x.UseReservationRoomId != null && x.ReferentType == null && (x.PostMode == null || x.PostMode == 0),
            select: x => new { x.Id, x.ReservationId, x.UseReservationRoomId, x.TotalFirstTax, x.Total, x.TotalDiscount, x.IsNET, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct)).Where(x => x.TotalDiscount == 0).ToList();
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var stayIds = rows.Select(x => x.UseReservationRoomId!.Value).Distinct().ToList();
        var priceRows = (await _prices.SearchAsync(
                predicate: x => stayIds.Contains(x.ReservationRoomId) && x.IsEffective && x.Date >= day && x.Date < next,
                select: x => new { x.Id, x.ReservationRoomId, x.Price, x.IsNET }, cancellationToken: ct))
            .GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First());

        var mismatched = rows
            .Where(x => priceRows.TryGetValue(x.UseReservationRoomId!.Value, out var price) && price.Price != (EffectiveNet(price.IsNET, x.IsNET) ? x.Total : x.TotalFirstTax))
            .OrderBy(x => x.Id)
            .ToList();
        if (mismatched.Count == 0)
            return NightAuditCheckResult.Pass();

        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, mismatched.Select(x => x.ReservationId), ct);
        var count = FolioNightAuditText.Number(mismatched.Count);
        var dayText = NightAuditRules.Day(day);
        return NightAuditCheckResult.From(mismatched.Select(x =>
        {
            var price = priceRows[x.UseReservationRoomId!.Value];
            var booking = bookings.GetValueOrDefault(x.ReservationId, FolioNightAuditText.Number(x.ReservationId));
            var written = EffectiveNet(price.IsNET, x.IsNET) ? x.Total : x.TotalFirstTax;
            return new NightAuditIssue(IssueCode,
                $"Tiền phòng ghi {FolioNightAuditText.Money(written)} khác giá chốt {FolioNightAuditText.Money(price.Price)} (giao dịch {FolioNightAuditText.Number(x.Id)}, đơn {booking}). " +
                $"Có {count} giao dịch tiền phòng khác giá đã chốt ngày {dayText}",
                NightAuditIssueLevel.Warning, $"Đơn {booking}", x.CreatedUser, x.CreatedDate, FolioNightAuditText.FolioLink(x.ReservationId));
        }));
    }
}

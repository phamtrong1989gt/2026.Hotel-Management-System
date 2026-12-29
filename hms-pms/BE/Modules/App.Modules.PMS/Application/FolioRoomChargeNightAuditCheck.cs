using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-06 <c>THIEU_TIEN_PHONG</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-42; F-11-02 R-11-02-23; A-114 mục 2). Lớp MỚI của module Folio, KHÔNG đổi logic Folio. CHỈ ĐỌC.
/// Mọi phòng-đơn <c>Checkin</c> thuê NGÀY có đêm D nằm trong kỳ ở (ngày nhận ≤ D &lt; ngày trả) phải đủ tiền phòng đêm D; thuê giờ không bị chặn khi đang ở. Phạm vi CHỈ ngày D (R-11-02-13 — không quét lịch sử).
/// <para>DẠNG TẬP (A-123(3); R-11-02-10): ba truy vấn theo khách sạn — phòng-đơn có đêm D · phòng đã có giao dịch tiền phòng GỐC hiệu lực ngày D · giá chốt đêm D. Định nghĩa «đủ» lấy ĐÚNG như VW-06
/// <see cref="FolioBalanceView.GetRoomFactsAsync"/> (R-08-09-8…15): giao dịch <c>ROOM_DAY</c> không ở trang 100, không là dòng điều chỉnh một phần (<c>ReferentType</c> 2), không là dòng bổ sung F-08-08
/// (<c>PostMode</c> 1), tính theo phòng PHÁT SINH (<c>UseReservationRoomId</c>); đêm có giá chốt 0 hoặc mọi dòng giá đã hết hiệu lực là miễn. Đổi định nghĩa ở VW-06 thì đổi cùng ở đây (test so cùng kết quả).</para>
/// Lối sửa (dev 2026-12-12, tính tiền phòng chuyển hẳn về Folio): <c>FixLink</c> mở Folio của đơn; tính cả khách sạn bằng nút đầu trang của màn Folio (F-08-06).
/// </summary>
public sealed class FolioRoomChargeNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "THIEU_TIEN_PHONG";

    private const string RoomDay = "ROOM_DAY";
    private const byte ReferentPartialAdjust = 2;
    private const byte PostModeAdjustment = 1;

    private readonly IReservationRoomRepository _rooms;
    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IRoomRepository _catalog;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, giao dịch, giá chốt, phòng, đơn (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="prices">Repository giá chốt.</param>
    /// <param name="catalog">Repository phòng (mã phòng cho thông điệp).</param>
    /// <param name="reservations">Repository đơn (mã đơn cho cột Đối tượng).</param>
    public FolioRoomChargeNightAuditCheck(IReservationRoomRepository rooms, ITransactionRepository transactions, IReservationRoomPriceRepository prices, IRoomRepository catalog,
        IReservationRepository reservations)
    {
        _rooms = rooms;
        _transactions = transactions;
        _prices = prices;
        _catalog = catalog;
        _reservations = reservations;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-06", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-06 «Theo ngày» (R-11-06-15): đêm D của phòng-đơn thuê ngày — chế độ Scan xét cả phòng-đơn đã Check-out (nhánh scan bên dưới); điều kiện tiền phòng đọc theo ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var missing = await MissingAsync(_rooms, _transactions, _prices, context, ct);
        if (missing.Count == 0)
            return NightAuditCheckResult.Pass();

        var codes = await ReservationNightAuditText.RoomCodesAsync(_catalog, missing.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, missing.Select(x => x.ReservationId), ct);
        var day = NightAuditRules.Day(context.BusinessDate.Date);
        var issues = missing.Select(x => new NightAuditIssue(IssueCode, $"{ReservationNightAuditText.RoomLabel(x.RoomId, codes)} chưa ghi tiền phòng ngày {day}", NightAuditIssueLevel.Block,
            $"Đơn {bookings.GetValueOrDefault(x.ReservationId, FolioNightAuditText.Number(x.ReservationId))}",
            FixLink: FolioNightAuditText.DayClosed(context) ? null : FolioNightAuditText.FolioLink(x.ReservationId)));
        return NightAuditCheckResult.From(issues);
    }

    /// <summary>Phòng-đơn thuê ngày còn thiếu tiền phòng đêm D.</summary>
    internal sealed record MissingNight(int Id, int ReservationId, int? RoomId);

    /// <summary>Hàm làm gì: các phòng-đơn còn thiếu tiền phòng đêm D — MỘT định nghĩa «đêm thiếu tiền» cho NA-06 và NA-24. Tham số: repository phòng-đơn, giao dịch, giá chốt; ngữ cảnh; token huỷ. Trả về: danh sách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="prices">Repository giá chốt.</param>
    /// <param name="context">Ngữ cảnh cổng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn thiếu tiền.</returns>
    internal static Task<List<MissingNight>> MissingAsync(IReservationRoomRepository stays, ITransactionRepository transactions, IReservationRoomPriceRepository prices,
        NightAuditCheckContext context, CancellationToken ct)
        => MissingAsync(stays, transactions, prices, context.BusinessDate, context.Mode == NightAuditCheckMode.Scan, null, ct);   // Rà soát (R-11-06-15): ngày đã qua ⇒ phòng-đơn ở đêm D có thể đã Check-out — chế độ Scan xét cả Checkout; Đóng ngày chỉ Checkin

    /// <summary>
    /// Hàm làm gì: phần chung của NA-06, NA-24 và «Việc hôm nay» của một đơn (VW-06 <see cref="IFolioBalanceView.GetRoomsMissingNightAsync"/>) — phòng-đơn thuê ngày có đêm <paramref name="date"/> trong kỳ ở mà chưa đủ tiền phòng đêm đó.
    /// Tham số: ba repository; ngày xét; xét cả phòng đã Check-out; đơn (trống = cả khách sạn); token huỷ. Trả về: danh sách. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="prices">Repository giá chốt.</param>
    /// <param name="date">Ngày xét (đêm D).</param>
    /// <param name="scan">true: xét cả phòng-đơn đã Check-out.</param>
    /// <param name="reservationId">Chỉ xét một đơn; trống = cả khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn thiếu tiền.</returns>
    internal static async Task<List<MissingNight>> MissingAsync(IReservationRoomRepository stays, ITransactionRepository transactions, IReservationRoomPriceRepository prices,
        DateTime date, bool scan, int? reservationId, CancellationToken ct)
    {
        var night = date.Date;
        var next = night.AddDays(1);
        var rows = await stays.SearchAsync(
            predicate: x => (reservationId == null || x.ReservationId == reservationId) && (x.Status == EReservationRoomStatus.Checkin || (scan && x.Status == EReservationRoomStatus.Checkout)) && x.RentalType == ERentalType.Day && x.CheckInTime < next && x.CheckOutTime >= next,
            orderBy: q => q.OrderBy(x => x.ReservationId).ThenBy(x => x.Id),
            select: x => new { x.Id, x.ReservationId, x.RoomId },
            cancellationToken: ct);
        if (rows.Count == 0)
            return [];

        var ids = rows.Select(x => x.Id).ToList();
        var paid = (await transactions.SearchAsync(
                predicate: x => x.DateSystem >= night && x.DateSystem < next && x.BindingCode == RoomDay && x.Page != FolioRules.CancelledPage
                                && x.ReferentType != ReferentPartialAdjust && x.PostMode != PostModeAdjustment && x.UseReservationRoomId != null && ids.Contains(x.UseReservationRoomId.Value),
                select: x => x.UseReservationRoomId!.Value, cancellationToken: ct))
            .ToHashSet();
        var frozen = await prices.SearchAsync(predicate: x => ids.Contains(x.ReservationRoomId) && x.Date >= night && x.Date < next, select: x => new { x.ReservationRoomId, x.IsEffective, x.Price }, cancellationToken: ct);
        var exempt = frozen.GroupBy(x => x.ReservationRoomId)
            .Where(g => g.All(x => !x.IsEffective) || g.Any(x => x.IsEffective && x.Price == 0))
            .Select(g => g.Key)
            .ToHashSet();

        return rows.Where(x => !paid.Contains(x.Id) && !exempt.Contains(x.Id)).Select(x => new MissingNight(x.Id, x.ReservationId, x.RoomId)).ToList();
    }
}

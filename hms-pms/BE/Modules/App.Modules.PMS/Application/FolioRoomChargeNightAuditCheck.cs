using System.Globalization;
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

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, giao dịch, giá chốt (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="prices">Repository giá chốt.</param>
    public FolioRoomChargeNightAuditCheck(IReservationRoomRepository rooms, ITransactionRepository transactions, IReservationRoomPriceRepository prices)
    {
        _rooms = rooms;
        _transactions = transactions;
        _prices = prices;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-06", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-06 «Theo ngày» (R-11-06-15): đêm D của phòng-đơn thuê ngày — chế độ Scan xét cả phòng-đơn đã Check-out (nhánh scan bên dưới); điều kiện tiền phòng đọc theo ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var night = context.BusinessDate.Date;
        var next = night.AddDays(1);
        // Rà soát (R-11-06-15): ngày đã qua ⇒ phòng-đơn ở đêm D có thể đã Check-out — chế độ Scan xét cả Checkout; Đóng ngày giữ nguyên (chỉ Checkin).
        var scan = context.Mode == NightAuditCheckMode.Scan;
        var rows = await _rooms.SearchAsync(
            predicate: x => (x.Status == EReservationRoomStatus.Checkin || (scan && x.Status == EReservationRoomStatus.Checkout)) && x.RentalType == ERentalType.Day && x.CheckInTime < next && x.CheckOutTime >= next,
            orderBy: q => q.OrderBy(x => x.ReservationId).ThenBy(x => x.Id),
            select: x => new { x.Id, x.ReservationId },
            cancellationToken: ct);
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var ids = rows.Select(x => x.Id).ToList();
        var paid = (await _transactions.SearchAsync(
                predicate: x => x.DateSystem >= night && x.DateSystem < next && x.BindingCode == RoomDay && x.Page != FolioRules.CancelledPage
                                && x.ReferentType != ReferentPartialAdjust && x.PostMode != PostModeAdjustment && x.UseReservationRoomId != null && ids.Contains(x.UseReservationRoomId.Value),
                select: x => x.UseReservationRoomId!.Value, cancellationToken: ct))
            .ToHashSet();
        var prices = await _prices.SearchAsync(predicate: x => ids.Contains(x.ReservationRoomId) && x.Date >= night && x.Date < next, select: x => new { x.ReservationRoomId, x.IsEffective, x.Price }, cancellationToken: ct);
        var exempt = prices.GroupBy(x => x.ReservationRoomId)
            .Where(g => g.All(x => !x.IsEffective) || g.Any(x => x.IsEffective && x.Price == 0))
            .Select(g => g.Key)
            .ToHashSet();

        var day = NightAuditRules.Day(night);
        var issues = rows.Where(x => !paid.Contains(x.Id) && !exempt.Contains(x.Id))
            .Select(x => new NightAuditIssue(IssueCode, $"Phòng-đơn {x.Id.ToString(CultureInfo.InvariantCulture)} chưa ghi tiền phòng ngày {day}", NightAuditIssueLevel.Block,
                $"Đơn {x.ReservationId.ToString(CultureInfo.InvariantCulture)}", FixLink: FolioNightAuditText.DayClosed(context) ? null : FolioNightAuditText.FolioLink(x.ReservationId)));
        return NightAuditCheckResult.From(issues);
    }
}

using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-03 <c>KHACH_CHUA_DEN</c> (Chặn, hợp đồng 0.4.46, D92) — kiểm MOD-06 đăng ký vào GATE-05 (F-06-07 R-06-07-43; F-11-02 R-11-02-22; A-114 mục 2). Lớp MỚI, CHỈ ĐỌC.
/// Phòng-đơn <c>Booked</c> có ngày nhận KHÔNG sau D (kể cả đơn tạm giữ); người thực hiện = <c>CreatedUser</c> / <c>CreatedDate</c> của ĐƠN; không có đường bỏ qua.
/// </summary>
public sealed class ReservationNotArrivedNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "KHACH_CHUA_DEN";

    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _catalog;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, đơn, phòng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="catalog">Repository phòng (mã phòng cho thông điệp).</param>
    public ReservationNotArrivedNightAuditCheck(IReservationRoomRepository rooms, IReservationRepository reservations, IRoomRepository catalog)
    {
        _rooms = rooms;
        _reservations = reservations;
        _catalog = catalog;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-03", "MOD-06", NightAuditGate.Close);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var dayAfter = context.BusinessDate.Date.AddDays(1);
        var rows = await _rooms.SearchAsync(
            predicate: x => x.Status == EReservationRoomStatus.Booked && x.CheckInTime < dayAfter,
            orderBy: q => q.OrderBy(x => x.ReservationId).ThenBy(x => x.Id),
            select: x => new { x.Id, x.ReservationId, x.RoomId, x.CheckInTime },
            cancellationToken: ct);
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var reservationIds = rows.Select(x => x.ReservationId).Distinct().ToList();
        var orders = (await _reservations.SearchAsync(predicate: x => reservationIds.Contains(x.Id), select: x => new { x.Id, x.BookingReference, x.CreatedUser, x.CreatedDate }, cancellationToken: ct))
            .ToDictionary(x => x.Id);
        var codes = await ReservationNightAuditText.RoomCodesAsync(_catalog, rows.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        var issues = rows.Select(x =>
        {
            var order = orders.GetValueOrDefault(x.ReservationId);
            var booking = order?.BookingReference ?? x.ReservationId.ToString(CultureInfo.InvariantCulture);
            return new NightAuditIssue(IssueCode, $"{ReservationNightAuditText.RoomLabel(x.RoomId, codes)} của đơn {booking} chưa đến, ngày nhận {NightAuditRules.Day(x.CheckInTime)}: đánh dấu No-show hoặc sửa ngày",
                NightAuditIssueLevel.Block, $"Đơn {booking}", order?.CreatedUser, order?.CreatedDate, $"/main/reservation?reservationId={x.ReservationId}");
        });
        return NightAuditCheckResult.From(issues);
    }
}

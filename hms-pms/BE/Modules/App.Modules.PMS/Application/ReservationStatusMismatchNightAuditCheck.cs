using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-26 <c>TRANG_THAI_DON_LECH</c> (Cảnh báo cần lý do) — kiểm MOD-06 đăng ký vào GATE-05 (F-06-07 R-06-07-44). CHỈ ĐỌC, KHÔNG tự sửa. Trạng thái lưu ở đơn khác trạng thái tính từ các phòng-đơn (SM-01).
/// <para>Phạm vi: đơn có phòng-đơn đổi trạng thái trong ngày D, cộng đơn tạo sau lần đóng ngày gần nhất (chưa đóng ngày lần nào ⇒ mọi đơn; Rà soát ⇒ đơn tạo trong khung giờ của ngày D).</para>
/// </summary>
public sealed class ReservationStatusMismatchNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "TRANG_THAI_DON_LECH";

    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _stays;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository đơn, phòng-đơn (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="stays">Repository phòng-đơn.</param>
    public ReservationStatusMismatchNightAuditCheck(IReservationRepository reservations, IReservationRoomRepository stays)
    {
        _reservations = reservations;
        _stays = stays;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-26", "MOD-06", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-26 «Theo ngày».</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = DateOnly.FromDateTime(context.BusinessDate);
        var changed = (await _stays.SearchAsync(predicate: x => x.StatusDateSystem == day, select: x => x.ReservationId, cancellationToken: ct)).Distinct().ToList();

        var scan = context.Mode == NightAuditCheckMode.Scan;
        var after = scan ? context.DayStartAt : context.LastCloseAt;
        var until = scan ? context.DayEndAt : DateTime.MaxValue;
        var created = (await _reservations.SearchAsync(
            predicate: x => after == null || (x.CreatedDate > after && x.CreatedDate <= until),
            select: x => x.Id, cancellationToken: ct)).ToList();

        var ids = changed.Concat(created).Distinct().ToList();
        if (ids.Count == 0)
            return NightAuditCheckResult.Pass();

        var orders = (await _reservations.SearchAsync(predicate: x => ids.Contains(x.Id),
            select: x => new { x.Id, x.BookingReference, x.Status, x.CreatedUser, x.CreatedDate, x.UpdatedUser, x.UpdatedDate }, cancellationToken: ct)).ToList();
        var rooms = (await _stays.SearchAsync(predicate: x => ids.Contains(x.ReservationId), select: x => new { x.ReservationId, x.Status }, cancellationToken: ct))
            .ToLookup(x => x.ReservationId, x => x.Status);

        var issues = new List<NightAuditIssue>();
        foreach (var order in orders.OrderBy(x => x.Id))
        {
            var derived = ReservationService.DeriveStatus(rooms[order.Id].ToList());
            if (derived == order.Status)
                continue;

            issues.Add(new NightAuditIssue(IssueCode,
                $"Đơn {order.BookingReference} đang lưu {order.Status.ToDisplayName()}, tính theo phòng-đơn phải là {derived.ToDisplayName()}",
                NightAuditIssueLevel.ReasonWarning, $"Đơn {order.BookingReference}", order.UpdatedUser ?? order.CreatedUser, order.UpdatedDate ?? order.CreatedDate,
                $"/main/reservation?reservationId={order.Id.ToString(CultureInfo.InvariantCulture)}"));
        }

        return NightAuditCheckResult.From(issues);
    }
}

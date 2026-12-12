using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-15 <c>TIEN_PHONG_TRUNG</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-48). CHỈ ĐỌC, dạng tập theo khách sạn.
/// Giao dịch ngày D còn hiệu lực (không trang 100, không là dòng bổ sung <c>PostMode</c> 1, không là dòng điều chỉnh <c>ReferentType</c> Edit): hai dòng cùng (phòng phát sinh, mã gán) của
/// <c>ROOM_DAY</c> / <c>EAL_IN</c> / <c>EAL_OUT</c> là một vướng; <c>ROOM_HOUR</c> thì đếm mọi dòng hiệu lực của phòng ghi sau <c>ActualCheckInTime</c> (không theo ngày).
/// Lối sửa: Folio của đơn (huỷ dòng ghi trùng cùng ngày hệ thống); ngày đã đóng (Rà soát) thì không có lối sửa (R-11-06-21).
/// </summary>
public sealed class FolioDuplicateRoomChargeNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "TIEN_PHONG_TRUNG";

    private const byte ReferentEdit = 2;
    private const byte PostModeNormal = 0;

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomRepository _stays;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _rooms;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, phòng-đơn, đơn, phòng (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="rooms">Repository phòng.</param>
    public FolioDuplicateRoomChargeNightAuditCheck(ITransactionRepository transactions, IReservationRoomRepository stays, IReservationRepository reservations, IRoomRepository rooms)
    {
        _transactions = transactions;
        _stays = stays;
        _reservations = reservations;
        _rooms = rooms;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-15", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-15 «Theo ngày» — điều kiện đọc theo ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var bindings = FolioRules.RoomBindings;
        var charges = (await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next && x.Page != FolioRules.CancelledPage && x.UseReservationRoomId != null && bindings.Contains(x.BindingCode!)
                            && (x.PostMode == null || x.PostMode == PostModeNormal) && (x.ReferentType == null || x.ReferentType != ReferentEdit),
            select: x => new { x.Id, x.ReservationId, Stay = x.UseReservationRoomId!.Value, x.BindingCode, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct)).ToList();
        if (charges.Count == 0)
            return NightAuditCheckResult.Pass();

        // Nhóm trùng: (phòng-đơn, mã gán, mã đơn, số dòng, người ghi dòng SAU, giờ ghi dòng sau).
        var groups = charges.Where(x => x.BindingCode != FolioRules.BindingRoomHour)
            .GroupBy(x => (x.Stay, x.BindingCode))
            .Where(g => g.Count() > 1)
            .Select(g =>
            {
                var last = g.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).Last();
                return (g.Key.Stay, g.Key.BindingCode, last.ReservationId, Count: g.Count(), last.CreatedUser, last.CreatedDate);
            })
            .ToList();

        var hourStays = charges.Where(x => x.BindingCode == FolioRules.BindingRoomHour).Select(x => x.Stay).Distinct().ToList();
        if (hourStays.Count > 0)
        {
            var arrivals = (await _stays.SearchAsync(predicate: x => hourStays.Contains(x.Id), select: x => new { x.Id, x.ActualCheckInTime }, cancellationToken: ct))
                .ToDictionary(x => x.Id, x => x.ActualCheckInTime);
            var hours = await _transactions.SearchAsync(
                predicate: x => x.BindingCode == FolioRules.BindingRoomHour && x.Page != FolioRules.CancelledPage && x.UseReservationRoomId != null && hourStays.Contains(x.UseReservationRoomId.Value)
                                && (x.PostMode == null || x.PostMode == PostModeNormal) && (x.ReferentType == null || x.ReferentType != ReferentEdit),
                select: x => new { x.Id, x.ReservationId, Stay = x.UseReservationRoomId!.Value, x.CreatedUser, x.CreatedDate },
                cancellationToken: ct);
            foreach (var group in hours.GroupBy(x => x.Stay))
            {
                var arrived = arrivals.GetValueOrDefault(group.Key);
                var counted = group.Where(x => arrived is null || x.CreatedDate > arrived.Value).OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).ToList();
                if (counted.Count > 1)
                    groups.Add((group.Key, FolioRules.BindingRoomHour, counted[^1].ReservationId, counted.Count, counted[^1].CreatedUser, counted[^1].CreatedDate));
            }
        }

        if (groups.Count == 0)
            return NightAuditCheckResult.Pass();

        var labels = await FolioNightAuditText.StayLabelsAsync(_stays, _rooms, groups.Select(x => x.Stay).ToList(), ct);
        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, groups.Select(x => x.ReservationId), ct);
        var closed = FolioNightAuditText.DayClosed(context);
        var total = FolioNightAuditText.Number(groups.Count);
        var dayText = NightAuditRules.Day(day);
        var issues = groups.OrderBy(x => x.ReservationId).ThenBy(x => x.Stay).ThenBy(x => x.BindingCode, StringComparer.Ordinal).Select(x =>
        {
            var booking = bookings.GetValueOrDefault(x.ReservationId, FolioNightAuditText.Number(x.ReservationId));
            var label = labels.GetValueOrDefault(x.Stay, $"Phòng-đơn {FolioNightAuditText.Number(x.Stay)}");
            return new NightAuditIssue(IssueCode,
                $"{label} (đơn {booking}) có {FolioNightAuditText.Number(x.Count)} giao dịch {FolioNightAuditText.BindingName(x.BindingCode)} ghi trùng. Có {total} bộ tiền phòng ghi trùng ngày {dayText}",
                NightAuditIssueLevel.Block, $"Đơn {booking}", x.CreatedUser, x.CreatedDate, closed ? null : FolioNightAuditText.FolioLink(x.ReservationId));
        });
        return NightAuditCheckResult.From(issues);
    }
}

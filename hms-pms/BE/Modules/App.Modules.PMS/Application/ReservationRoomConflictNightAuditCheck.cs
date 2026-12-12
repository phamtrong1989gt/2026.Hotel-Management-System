using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-25 — xung đột phòng, kiểm MOD-06 đăng ký vào GATE-05 (F-06-07 R-06-07-41..43). CHỈ ĐỌC, xét TRẠNG THÁI HIỆN TẠI của các phòng-đơn còn mở (Booked · In-house):
/// (a) <c>PHONG_CHECKIN_TRUNG</c> (Chặn) hai phòng-đơn In-house cùng phòng; (b) <c>CHECKIN_THIEU_PHONG</c> (Chặn) In-house không có phòng; (c) <c>LICH_PHONG_GIAO_NHAU</c> (Cảnh báo)
/// hai lịch cùng phòng giao nhau kể cả thời gian dọn CF-17 (cặp đã tính ở (a) không đếm lại); (d) <c>CHECKIN_PHONG_KHOA</c> (Cảnh báo) In-house ở phòng đã ngừng sử dụng hoặc đang khoá.
/// </summary>
public sealed class ReservationRoomConflictNightAuditCheck : INightAuditCheck
{
    /// <summary>Hai phòng-đơn In-house cùng một phòng.</summary>
    public const string CodeDoubleCheckin = "PHONG_CHECKIN_TRUNG";

    /// <summary>Phòng-đơn In-house không gán phòng.</summary>
    public const string CodeMissingRoom = "CHECKIN_THIEU_PHONG";

    /// <summary>Lịch hai phòng-đơn cùng phòng giao nhau.</summary>
    public const string CodeOverlap = "LICH_PHONG_GIAO_NHAU";

    /// <summary>Đang In-house ở phòng ngừng sử dụng / bị khoá.</summary>
    public const string CodeBlockedRoom = "CHECKIN_PHONG_KHOA";

    private static readonly EReservationRoomStatus[] OpenStatuses = [EReservationRoomStatus.Booked, EReservationRoomStatus.Checkin];

    private readonly IReservationRoomRepository _stays;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _rooms;
    private readonly IRoomBlockRepository _blocks;
    private readonly IHotelRepository _hotels;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, đơn, phòng, khoá phòng, khách sạn (CF-17). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="blocks">Repository khoá phòng.</param>
    /// <param name="hotels">Repository khách sạn.</param>
    public ReservationRoomConflictNightAuditCheck(IReservationRoomRepository stays, IReservationRepository reservations, IRoomRepository rooms, IRoomBlockRepository blocks, IHotelRepository hotels)
    {
        _stays = stays;
        _reservations = reservations;
        _rooms = rooms;
        _blocks = blocks;
        _hotels = hotels;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-25", "MOD-06", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-25 «Hiện tại» — ngày nghiệp vụ là ngày hệ thống.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var stays = (await _stays.SearchAsync(
            predicate: x => OpenStatuses.Contains(x.Status),
            select: x => new Stay(x.Id, x.ReservationId, x.RoomId, x.Status, x.CheckInTime, x.CheckOutTime, x.CreatedUser, x.CreatedDate, x.UpdatedUser, x.UpdatedDate),
            cancellationToken: ct)).ToList();
        if (stays.Count == 0)
            return NightAuditCheckResult.Pass();

        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == context.HotelId, cancellationToken: ct);
        var buffer = hotel?.CleaningBufferMinutes ?? 0;

        var missingRoom = stays.Where(x => x.Status == EReservationRoomStatus.Checkin && x.RoomId is null).OrderBy(x => x.Id).ToList();
        var doubles = new List<(Stay First, Stay Later)>();
        var overlaps = new List<(Stay First, Stay Later)>();
        foreach (var group in stays.Where(x => x.RoomId is not null).GroupBy(x => x.RoomId!.Value).OrderBy(g => g.Key))
        {
            var ordered = group.OrderBy(x => x.CheckInTime).ThenBy(x => x.Id).ToList();
            var checkedIn = ordered.Where(x => x.Status == EReservationRoomStatus.Checkin).OrderBy(x => x.ChangedAt).ThenBy(x => x.Id).ToList();
            doubles.AddRange(checkedIn.Skip(1).Select(x => (checkedIn[0], x)));

            for (var i = 0; i < ordered.Count; i++)
                for (var j = i + 1; j < ordered.Count; j++)
                {
                    var a = ordered[i];
                    var b = ordered[j];
                    // Sắp theo giờ đến: b bắt đầu sau khi a (cộng giờ dọn) đã xong thì mọi phòng-đơn sau b cũng vậy.
                    if (b.CheckInTime >= a.CheckOutTime.AddMinutes(Math.Max(buffer, 0)))
                        break;
                    if (a.Status == EReservationRoomStatus.Checkin && b.Status == EReservationRoomStatus.Checkin)
                        continue;   // đã tính ở (a)
                    if (ReservationRules.Overlaps(a.CheckInTime, a.CheckOutTime, b.CheckInTime, b.CheckOutTime, buffer))
                        overlaps.Add((a, b));
                }
        }

        var blocked = await BlockedAsync(stays, context.BusinessDate.Date, ct);

        if (missingRoom.Count + doubles.Count + overlaps.Count + blocked.Count == 0)
            return NightAuditCheckResult.Pass();

        var involved = missingRoom
            .Concat(doubles.SelectMany(x => new[] { x.First, x.Later }))
            .Concat(overlaps.SelectMany(x => new[] { x.First, x.Later }))
            .Concat(blocked.Select(x => x.Stay))
            .ToList();
        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, involved.Select(x => x.ReservationId), ct);
        var codes = await ReservationNightAuditText.RoomCodesAsync(_rooms, involved.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value), ct);
        string Booking(Stay x) => bookings.GetValueOrDefault(x.ReservationId, x.ReservationId.ToString(CultureInfo.InvariantCulture));
        string Room(Stay x) => codes.GetValueOrDefault(x.RoomId ?? 0, "?");
        static string Span(Stay x) => $"{x.CheckInTime.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture)} - {x.CheckOutTime.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture)}";
        static string Link(Stay x) => $"/main/reservation?reservationId={x.ReservationId.ToString(CultureInfo.InvariantCulture)}";

        var issues = new List<NightAuditIssue>();
        // Thứ tự: hai mức Chặn đứng trước để không bị cắt khỏi danh sách chi tiết.
        issues.AddRange(doubles.Select(x => new NightAuditIssue(CodeDoubleCheckin,
            $"Phòng {Room(x.Later)} đang có hai phòng-đơn cùng In-house (đơn {Booking(x.First)} và đơn {Booking(x.Later)})",
            NightAuditIssueLevel.Block, $"Đơn {Booking(x.Later)}", x.Later.ChangedBy, x.Later.ChangedAt, Link(x.Later))));
        // Không màn nào sửa được «In-house mà không có phòng» ⇒ không đường dẫn sửa, giao diện hiện nút nhờ hỗ trợ (R-06-07-43).
        issues.AddRange(missingRoom.Select(x => new NightAuditIssue(CodeMissingRoom,
            $"Đơn {Booking(x)}: phòng-đơn {x.Id.ToString(CultureInfo.InvariantCulture)} đang In-house nhưng không có phòng. Cần kỹ thuật viên hỗ trợ",
            NightAuditIssueLevel.Block, $"Đơn {Booking(x)}", x.ChangedBy, x.ChangedAt)));
        issues.AddRange(overlaps.Select(x => new NightAuditIssue(CodeOverlap,
            $"Phòng {Room(x.Later)}: lịch của đơn {Booking(x.First)} ({Span(x.First)}) giao với đơn {Booking(x.Later)} ({Span(x.Later)})",
            NightAuditIssueLevel.Warning, $"Đơn {Booking(x.Later)}", x.Later.ChangedBy, x.Later.ChangedAt, Link(x.Later))));
        issues.AddRange(blocked.Select(x => new NightAuditIssue(CodeBlockedRoom,
            $"Đơn {Booking(x.Stay)}: phòng {Room(x.Stay)} đang In-house nhưng phòng {x.Why}",
            NightAuditIssueLevel.Warning, $"Đơn {Booking(x.Stay)}", x.Stay.ChangedBy, x.Stay.ChangedAt, Link(x.Stay))));
        return NightAuditCheckResult.From(issues);
    }

    /// <summary>Hàm làm gì: điểm (d) — phòng-đơn In-house ở phòng đã ngừng sử dụng hoặc đang trong khoá còn hiệu lực ở ngày D. Tham số: phòng-đơn mở, ngày D, token. Trả về: danh sách (phòng-đơn, lý do). Tác dụng phụ: chỉ đọc CSDL.</summary>
    /// <param name="stays">Phòng-đơn còn mở.</param>
    /// <param name="day">Ngày D.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task<List<(Stay Stay, string Why)>> BlockedAsync(IReadOnlyList<Stay> stays, DateTime day, CancellationToken ct)
    {
        var checkedIn = stays.Where(x => x.Status == EReservationRoomStatus.Checkin && x.RoomId is not null).ToList();
        if (checkedIn.Count == 0)
            return [];

        var roomIds = checkedIn.Select(x => x.RoomId!.Value).Distinct().ToList();
        var stopped = (await _rooms.SearchAsync(predicate: x => roomIds.Contains(x.Id) && !x.Status, select: x => x.Id, cancellationToken: ct)).ToHashSet();
        var next = day.AddDays(1);
        var locked = (await _blocks.SearchAsync(
                predicate: x => roomIds.Contains(x.RoomId) && x.StartDate < next && (x.ActualEndDate == null || x.ActualEndDate >= next),
                select: x => new { x.RoomId, x.StartDate, x.PlannedEndDate, x.ActualEndDate }, cancellationToken: ct))
            .Where(x => RoomBlockRules.EffectiveFrom(x.StartDate) <= day && (RoomBlockRules.EffectiveTo(x.PlannedEndDate, x.ActualEndDate, day) is not { } to || day < to))
            .Select(x => x.RoomId)
            .ToHashSet();

        return checkedIn
            .Where(x => stopped.Contains(x.RoomId!.Value) || locked.Contains(x.RoomId!.Value))
            .OrderBy(x => x.Id)
            .Select(x => (x, stopped.Contains(x.RoomId!.Value) ? "đã ngừng sử dụng" : "đang bị khoá"))
            .ToList();
    }

    private sealed record Stay(int Id, int ReservationId, int? RoomId, EReservationRoomStatus Status, DateTime CheckInTime, DateTime CheckOutTime, int CreatedUser, DateTime CreatedDate,
        int? UpdatedUser, DateTime? UpdatedDate)
    {
        /// <summary>Người ghi phòng-đơn gần nhất.</summary>
        public int ChangedBy => UpdatedUser ?? CreatedUser;

        /// <summary>Lúc ghi phòng-đơn gần nhất.</summary>
        public DateTime ChangedAt => UpdatedDate ?? CreatedDate;
    }
}

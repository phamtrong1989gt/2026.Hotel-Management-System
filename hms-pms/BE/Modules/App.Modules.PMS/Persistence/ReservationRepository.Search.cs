using PTCore.Common;
using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Truy vấn danh sách đơn (F-06-01) của <see cref="ReservationRepository"/>: điều kiện số phòng và họ tên khách ĐANG Ở nằm trong CÙNG truy vấn (R-06-01-6) để tổng số dòng và phân trang đúng.</summary>
public partial class ReservationRepository
{
    /// <summary>Tập khác của cùng ngữ cảnh — bộ lọc khách sạn trung tâm của <c>OperationalContext</c> áp cho mọi entity <c>IHotelScoped</c> nên không thấy khách sạn khác.</summary>
    private IQueryable<TOther> Other<TOther>() where TOther : class => _context.Set<TOther>().AsNoTracking();   // hotel-scope-ok: bộ lọc truy vấn trung tâm của OperationalContext áp cho entity IHotelScoped

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Mọi điều kiện thoả đồng thời. Từ khoá: chứa ở mã đặt phòng, họ tên người đặt, tên đặt phòng, điện thoại, email, mã trực tuyến, tên đối tác, số phòng của một phòng-đơn, họ tên khách ĐANG Ở (chưa có giờ rời) —
    /// không phân biệt hoa thường và dấu (<see cref="AccentInsensitiveFilter"/> của lõi); chuỗi ≥ 2 chữ số thêm điều kiện so dãy chữ số với điện thoại đã bỏ ký tự phân cách (R-06-01-5/6). Khoảng ngày: tồn tại phòng-đơn có phần ngày
    /// của giờ nhận / giờ trả trong khoảng (hai đầu tính cả, R-06-01-7).
    /// </remarks>
    public async Task<(List<Reservation> Items, int Total)> SearchFilteredAsync(ReservationSearchFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = await FilteredAsync(filter, ct);
        var total = await query.CountAsync(ct);
        // InHouseFirst: nhóm theo Reservation.Status (đúng nhãn hiện trên dòng — R-06-01-4) NGAY trong câu truy vấn để phân trang đúng.
        var ordered = filter.InHouseFirst
            ? query.OrderBy(x => x.Status == EReservationRoomStatus.Checkin ? 0 : x.Status == EReservationRoomStatus.Booked ? 1 : 2).ThenByDescending(x => x.Id)
            : IsArrivalSort(filter.SortBy)
                ? OrderByArrival(query, filter.Ascending)
                : query.OrderByDynamic(filter.SortBy, filter.Ascending).ThenBy(x => x.Id);   // khoá phụ Id: trang ổn định khi cột sắp trùng giá trị (A-146, review R1 minor)
        var items = await ordered.Skip((Math.Max(filter.Page, 1) - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(ct);
        return (items, total);
    }

    /// <summary>Cột «Lưu trú» (khoá <c>Arrival</c>) không phải cột của <c>Reservation</c> nên không đi qua <c>OrderByDynamic</c>; so khoá ĐẦU, không phân biệt hoa thường (khuôn <c>ListStandard.ValidateSortBy</c>).</summary>
    private static bool IsArrivalSort(string sortBy) => string.Equals(sortBy.Split(',')[0].Trim(), "Arrival", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Sắp theo ngày đến (decisions #131): giờ nhận SỚM NHẤT của MỌI phòng-đơn — đúng giá trị <c>ReservationDTO.Arrival</c> đang hiện trên dòng; khoá phụ <c>Id</c> cho trang ổn định.
    /// Đơn không có phòng-đơn nào đứng đầu khi tăng, cuối khi giảm. Chỉ mục phục vụ: <c>IX_ReservationRoom_ReservationId_HotelId_CheckInTime</c>.
    /// </summary>
    private IOrderedQueryable<Reservation> OrderByArrival(IQueryable<Reservation> query, bool ascending)
    {
        var rooms = Other<ReservationRoom>();
        Expression<Func<Reservation, DateTime?>> arrival = x => rooms.Where(r => r.ReservationId == x.Id).Min(r => (DateTime?)r.CheckInTime);
        return (ascending ? query.OrderBy(arrival) : query.OrderByDescending(arrival)).ThenBy(x => x.Id);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên CÙNG tập đã lọc của <see cref="SearchFilteredAsync"/> (UI-06-01-3); bỏ điều kiện trạng thái là việc của người gọi.</remarks>
    public async Task<Dictionary<EReservationRoomStatus, int>> CountByStatusAsync(ReservationSearchFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return await (await FilteredAsync(filter, ct)).CountByKeyAsync(x => x.Status, ct);
    }

    /// <summary>Tập đơn đã áp MỌI điều kiện của <paramref name="filter"/> (chưa sắp, chưa phân trang) — dùng chung cho trang danh sách và hàng chip đếm.</summary>
    private async Task<IQueryable<Reservation>> FilteredAsync(ReservationSearchFilter filter, CancellationToken ct)
    {
        var query = (await ScopedQueryAsync(ct)).AsNoTracking();
        var rooms = Other<ReservationRoom>();

        // Cột của đơn (trạng thái, đối tác, ô lọc cột, tra cứu nâng cao): bộ tìm chuẩn của lõi đã dựng (decisions #94.1).
        if (filter.Predicate is not null)
            query = query.Where(filter.Predicate);
        if (!string.IsNullOrWhiteSpace(filter.OrdererName))
        {
            // Ô lọc cột «Người đặt» khớp CẢ họ tên (không dấu) LẪN điện thoại (chuỗi có ≥ 2 chữ số ⇒ so dãy số) — điện thoại là dòng phụ của cột (decisions #94.4).
            var byName = AccentInsensitiveFilter.Contains<Reservation>(filter.OrdererName, x => x.OrdererFullName)!;
            if (ReservationRulesDigits(filter.OrdererName) is { } nameDigits)
                byName = Or(byName, x => x.OrdererPhone != null
                    && x.OrdererPhone.Replace(" ", "").Replace(".", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(nameDigits));
            query = query.Where(byName);
        }
        if (!string.IsNullOrEmpty(filter.OrdererPhoneDigits))
        {
            var digits = filter.OrdererPhoneDigits;
            query = query.Where(x => x.OrdererPhone != null
                && x.OrdererPhone.Replace(" ", "").Replace(".", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(digits));
        }

        if (!string.IsNullOrWhiteSpace(filter.BookingName))
            query = query.Where(AccentInsensitiveFilter.Contains<Reservation>(filter.BookingName, x => x.BookingName)!);

        if (!string.IsNullOrWhiteSpace(filter.RoomCode))
        {
            var roomIds = Other<Room>().Where(AccentInsensitiveFilter.Contains<Room>(filter.RoomCode, x => x.Code)!).Select(x => x.Id);
            query = query.Where(x => rooms.Any(r => r.ReservationId == x.Id && r.RoomId != null && roomIds.Contains(r.RoomId.Value)));
        }

        if (!string.IsNullOrWhiteSpace(filter.GuestName))
        {
            var customerIds = Other<Customer>().Where(AccentInsensitiveFilter.Contains<Customer>(filter.GuestName, x => x.FullName)!).Select(x => x.Id);
            var byGuest = Other<ReservationRoomCustomer>().Where(g => g.CheckOutTime == null && customerIds.Contains(g.CustomerId))
                .Join(rooms, g => g.ReservationRoomId, r => r.Id, (g, r) => r.ReservationId);
            query = query.Where(x => byGuest.Contains(x.Id));
        }

        if (filter.ArrivalFrom is { } arrivalFrom && filter.ArrivalTo is { } arrivalTo)
        {
            var from = arrivalFrom.Date;
            var to = arrivalTo.Date.AddDays(1);
            query = query.Where(x => rooms.Any(r => r.ReservationId == x.Id && r.CheckInTime >= from && r.CheckInTime < to));
        }

        if (filter.DepartureFrom is { } departureFrom && filter.DepartureTo is { } departureTo)
        {
            var from = departureFrom.Date;
            var to = departureTo.Date.AddDays(1);
            query = query.Where(x => rooms.Any(r => r.ReservationId == x.Id && r.CheckOutTime >= from && r.CheckOutTime < to));
        }

        if (filter.OverdueHoldAt is { } overdueAt)
            query = query.Where(x => x.IsHold && x.HoldUntil != null && x.HoldUntil <= overdueAt
                && rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Booked));

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
            query = query.Where(KeywordPredicate(filter.Keyword, filter.PhoneDigits));
        if (filter.Shortcuts is { Count: > 0 } shortcuts)
            query = query.Where(ShortcutPredicate(shortcuts, filter.SystemDate, filter.Now, filter.OwingIds));
        if (filter.TodayKind is 1 or 2)
            query = query.Where(ShortcutPredicate([filter.TodayKind.Value], filter.SystemDate, filter.Now, filter.OwingIds));   // ô lọc cột «Hôm nay» — cùng điều kiện lối tắt 1 / 2
        return query;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] decisions #94.2 / #130: số đơn của từng lối tắt TRONG tập đã lọc (lối tắt đang bật bị bỏ — số mỗi chip không phụ thuộc chip đang chọn) — MỘT câu đếm tổng + MỘT câu đọc cờ (sáu cờ tính ở CSDL,
    /// chỉ trả các đơn rơi vào ít nhất một lối tắt) rồi cộng ở bộ nhớ; số không tăng theo số đơn. Lối tắt trùng nhau (vd đang ở và còn nợ) đếm ở cả hai.
    /// </remarks>
    public async Task<(int Total, Dictionary<int, int> Counts)> CountShortcutsAsync(ReservationSearchFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var shortcuts = filter.Shortcuts;
        filter.Shortcuts = null;
        IQueryable<Reservation> query;
        try { query = await FilteredAsync(filter, ct); }
        finally { filter.Shortcuts = shortcuts; }

        var rooms = Other<ReservationRoom>();
        var day = filter.SystemDate.Date;
        var dayEnd = day.AddDays(1);
        var now = filter.Now;
        var owing = filter.OwingIds.ToList();
        var unassigned = UnassignedTodayRooms(day, dayEnd);   // decisions #130 — CÙNG định nghĩa với ShortcutPredicate (lọc danh sách)
        var total = await query.CountAsync(ct);
        var flags = await query
            .Select(x => new
            {
                Arrival = rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Booked && r.CheckInTime >= day && r.CheckInTime < dayEnd),
                Departure = rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Checkin && r.CheckOutTime >= day && r.CheckOutTime < dayEnd),
                InHouse = rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Checkin),
                Hold = x.IsHold && x.HoldUntil != null && x.HoldUntil <= now && rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Booked),
                Owing = owing.Contains(x.Id),
                Unassigned = unassigned.Any(r => r.ReservationId == x.Id),
            })
            .Where(f => f.Arrival || f.Departure || f.InHouse || f.Hold || f.Owing || f.Unassigned)
            .ToListAsync(ct);
        var counts = new Dictionary<int, int>
        {
            [1] = flags.Count(f => f.Arrival), [2] = flags.Count(f => f.Departure), [3] = flags.Count(f => f.InHouse), [4] = flags.Count(f => f.Hold), [5] = flags.Count(f => f.Owing),
            [6] = flags.Count(f => f.Unassigned),
        };
        return (total, counts);
    }

    /// <summary>
    /// MỘT định nghĩa của lối tắt 6 «Chưa xếp hôm nay» (decisions #130): phòng-đơn Booked, CHƯA gán phòng (<c>RoomId</c> null), giờ nhận nằm trong NGÀY HỆ THỐNG [<paramref name="day"/>, <paramref name="dayEnd"/>) —
    /// cùng cách tính ngày với «Đến hôm nay». Dùng CHUNG cho lọc danh sách (<see cref="ShortcutPredicate"/>) và số đếm (<see cref="CountShortcutsAsync"/>) để hai đường không thể lệch nhau.
    /// </summary>
    private IQueryable<ReservationRoom> UnassignedTodayRooms(DateTime day, DateTime dayEnd)
        => Other<ReservationRoom>().Where(r => r.Status == EReservationRoomStatus.Booked && r.RoomId == null && r.CheckInTime >= day && r.CheckInTime < dayEnd);

    /// <summary>Điều kiện HOẶC của các lối tắt đang bật (1 Đến hôm nay · 2 Đi hôm nay · 3 Đang ở · 4 Tạm giữ quá hạn · 5 Còn nợ · 6 Chưa xếp hôm nay — khớp <c>EReservationShortcut</c>); mã lạ bị bỏ.</summary>
    private Expression<Func<Reservation, bool>> ShortcutPredicate(IReadOnlyCollection<int> shortcuts, DateTime systemDate, DateTime now, IReadOnlyCollection<int> owingIds)
    {
        var rooms = Other<ReservationRoom>();
        var day = systemDate.Date;
        var dayEnd = day.AddDays(1);
        var owing = owingIds.ToList();
        Expression<Func<Reservation, bool>>? predicate = null;
        void Add(Expression<Func<Reservation, bool>> part) => predicate = predicate is null ? part : Or(predicate, part);
        if (shortcuts.Contains(1)) Add(x => rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Booked && r.CheckInTime >= day && r.CheckInTime < dayEnd));
        if (shortcuts.Contains(2)) Add(x => rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Checkin && r.CheckOutTime >= day && r.CheckOutTime < dayEnd));
        if (shortcuts.Contains(3)) Add(x => rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Checkin));
        if (shortcuts.Contains(4)) Add(x => x.IsHold && x.HoldUntil != null && x.HoldUntil <= now && rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Booked));
        if (shortcuts.Contains(5)) Add(x => owing.Contains(x.Id));
        if (shortcuts.Contains(6))
        {
            var unassigned = UnassignedTodayRooms(day, dayEnd);
            Add(x => unassigned.Any(r => r.ReservationId == x.Id));
        }

        return predicate ?? (x => true);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] MỘT truy vấn đếm theo khách sạn (R-06-01-10): <c>IsHold</c>, còn ít nhất một phòng-đơn Booked, <c>HoldUntil</c> không sau <paramref name="now"/>; đơn <c>IsHold</c> false không bao giờ vào.</remarks>
    public async Task<int> CountOverdueHoldAsync(DateTime now, CancellationToken ct = default)
    {
        var rooms = Other<ReservationRoom>();
        var query = (await ScopedQueryAsync(ct)).AsNoTracking();
        return await query.CountAsync(x => x.IsHold && x.HoldUntil != null && x.HoldUntil <= now
            && rooms.Any(r => r.ReservationId == x.Id && r.Status == EReservationRoomStatus.Booked), ct);
    }

    private Expression<Func<Reservation, bool>> KeywordPredicate(string keyword, string? phoneDigits)
    {
        var partnerIds = Other<Partner>().Where(AccentInsensitiveFilter.Contains<Partner>(keyword, x => x.Name)!).Select(x => x.Id);
        var roomIds = Other<Room>().Where(AccentInsensitiveFilter.Contains<Room>(keyword, x => x.Code)!).Select(x => x.Id);
        var customerIds = Other<Customer>().Where(AccentInsensitiveFilter.Contains<Customer>(keyword, x => x.FullName)!).Select(x => x.Id);
        var rooms = Other<ReservationRoom>();
        var guests = Other<ReservationRoomCustomer>();

        // Số phòng của một phòng-đơn của đơn.
        var byRoom = rooms.Where(r => r.RoomId != null && roomIds.Contains(r.RoomId.Value)).Select(r => r.ReservationId);
        // Họ tên của MỌI khách đang ở (chưa có giờ rời) của mọi phòng-đơn; khách đã gỡ không khớp.
        var byGuest = guests.Where(g => g.CheckOutTime == null && customerIds.Contains(g.CustomerId))
            .Join(rooms, g => g.ReservationRoomId, r => r.Id, (g, r) => r.ReservationId);

        var text = AccentInsensitiveFilter.Contains<Reservation>(keyword,
            x => x.BookingReference, x => x.OrdererFullName, x => x.BookingName, x => x.OrdererPhone, x => x.OrdererEmail, x => x.OnlineCode)!;
        Expression<Func<Reservation, bool>> predicate = Or(text, x => partnerIds.Contains(x.PartnerId));
        predicate = Or(predicate, x => byRoom.Contains(x.Id));
        predicate = Or(predicate, x => byGuest.Contains(x.Id));
        if (!string.IsNullOrEmpty(phoneDigits))
            predicate = Or(predicate, x => x.OrdererPhone != null
                && x.OrdererPhone.Replace(" ", "").Replace(".", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneDigits));
        return predicate;
    }

    private static Expression<Func<Reservation, bool>> Or(Expression<Func<Reservation, bool>> left, Expression<Func<Reservation, bool>> right)
    {
        var parameter = left.Parameters[0];
        var body = Expression.OrElse(left.Body, ReplacingExpressionVisitor.Replace(right.Parameters[0], parameter, right.Body));
        return Expression.Lambda<Func<Reservation, bool>>(body, parameter);
    }

    /// <summary>Dãy chữ số của chuỗi lọc (≥ 2 chữ số) — cùng luật <c>ReservationRules.PhoneDigits</c> (R-06-01-6); ít hơn ⇒ null.</summary>
    private static string? ReservationRulesDigits(string text)
    {
        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());
        return digits.Length >= 2 ? digits : null;
    }
}

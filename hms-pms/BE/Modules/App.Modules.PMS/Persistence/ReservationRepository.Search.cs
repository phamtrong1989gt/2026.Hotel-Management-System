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
        var query = (await ScopedQueryAsync(ct)).AsNoTracking();
        var rooms = Other<ReservationRoom>();

        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.PartnerId is { } partnerId)
            query = query.Where(x => x.PartnerId == partnerId);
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

        var total = await query.CountAsync(ct);
        var ordered = query.OrderByDynamic(filter.SortBy, filter.Ascending);
        var items = await ordered.Skip((Math.Max(filter.Page, 1) - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(ct);
        return (items, total);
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
}

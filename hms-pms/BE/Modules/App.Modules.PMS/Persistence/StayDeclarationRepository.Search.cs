using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Common;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Truy vấn của module sở hữu #37 (Declaration) trên <see cref="StayDeclarationRepository"/>: lọc / đếm / phân trang hồ sơ khai báo và tìm phòng-đơn cần làm mới — mọi truy vấn xuất phát từ <c>ScopedQueryAsync</c> (đã lọc khách sạn của request).</summary>
public partial class StayDeclarationRepository
{
    /// <summary>Tập khác của cùng ngữ cảnh — bộ lọc khách sạn trung tâm của <c>OperationalContext</c> áp cho mọi entity <c>IHotelScoped</c> nên không thấy khách sạn khác.</summary>
    private IQueryable<TOther> Other<TOther>() where TOther : class => _context.Set<TOther>().AsNoTracking();   // hotel-scope-ok: bộ lọc truy vấn trung tâm của OperationalContext áp cho entity IHotelScoped

    /// <inheritdoc />
    /// <remarks>[Rule] Mặc định dòng thiếu khách đứng đầu, rồi <c>ArrivedAt</c> tăng dần, rồi Id (R-07-01-40); hồ sơ có <c>ErasureRequestedAt</c> LUÔN bị loại (R-07-01-36).</remarks>
    public async Task<(List<StayDeclaration> Items, int Total)> SearchFilteredAsync(StayDeclarationFilter filter, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = await FilteredAsync(filter, ct);
        var total = await query.CountAsync(ct);
        var page = Math.Max(pageIndex, 1);
        var items = await Ordered(query, filter).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<List<StayDeclaration>> ListFilteredAsync(StayDeclarationFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return await Ordered(await FilteredAsync(filter, ct), filter).ToListAsync(ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên tập đã lọc (bỏ điều kiện trạng thái là việc của người gọi).</remarks>
    public async Task<Dictionary<EStayDeclarationStatus, int>> CountByStatusAsync(StayDeclarationFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return await (await FilteredAsync(filter, ct)).CountByKeyAsync(x => x.Status, ct);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Phòng-đơn Checkin / Checkout có [ngày nhận, ngày trả] giao [<paramref name="from"/>, <paramref name="toExclusive"/>) (R-07-01-37) CỘNG phòng-đơn có hồ sơ còn hiệu lực mang giờ đến trong khoảng
    /// (để phòng-đơn đã rời tập Checkin / Checkout được đặt hết hiệu lực — R-07-01-4). Mỗi phòng-đơn một dòng, sắp theo đơn rồi phòng-đơn.
    /// </remarks>
    public async Task<List<StayRoomToRefresh>> FindRoomsToRefreshAsync(DateTime from, DateTime toExclusive, CancellationToken ct = default)
    {
        var declarations = (await ScopedQueryAsync(ct)).AsNoTracking();
        var inSet = await Other<ReservationRoom>()
            .Where(r => (r.Status == EReservationRoomStatus.Checkin || r.Status == EReservationRoomStatus.Checkout)
                        && r.CheckInTime < toExclusive && r.CheckOutTime >= from)
            .Select(r => new { r.Id, r.ReservationId })
            .ToListAsync(ct);
        var withRecords = await declarations
            .Where(x => !x.IsObsolete && x.ArrivedAt != null && x.ArrivedAt >= from && x.ArrivedAt < toExclusive)
            .Select(x => new { Id = x.ReservationRoomId, x.ReservationId })
            .Distinct()
            .ToListAsync(ct);

        return inSet.Concat(withRecords)
            .GroupBy(x => x.Id)
            .Select(g => new StayRoomToRefresh(g.Key, g.First().ReservationId))
            .OrderBy(x => x.ReservationId).ThenBy(x => x.ReservationRoomId)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<HashSet<int>> FindNonLodgingRoomIdsAsync(IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservationRoomIds);
        var ids = reservationRoomIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        var nonLodging = Other<RoomType>().Where(t => t.IsNonLodging);
        var found = await Other<ReservationRoom>()
            .Where(r => ids.Contains(r.Id) && nonLodging.Any(t => t.Id == r.RoomTypeId))
            .Select(r => r.Id)
            .ToListAsync(ct);
        return [.. found];
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một truy vấn dạng tập: phòng-đơn Checkin có giờ Check-in thực (trống thì giờ nhận) không muộn hơn <paramref name="checkedInBefore"/> mà KHÔNG có dòng hồ sơ <c>IsObsolete</c> false (R-07-04-18, 19, 24); không tính loại phòng «Không lưu trú» (R-07-01-52).</remarks>
    public async Task<List<StayRoomWithoutDeclaration>> FindCheckedInRoomsWithoutDeclarationAsync(DateTime checkedInBefore, CancellationToken ct = default)
    {
        var declarations = (await ScopedQueryAsync(ct)).AsNoTracking();
        var nonLodging = Other<RoomType>().Where(t => t.IsNonLodging);
        var rows = await Other<ReservationRoom>()
            .Where(r => r.Status == EReservationRoomStatus.Checkin
                        && !nonLodging.Any(t => t.Id == r.RoomTypeId)
                        && (r.ActualCheckInTime ?? r.CheckInTime) <= checkedInBefore
                        && !declarations.Any(d => d.ReservationRoomId == r.Id && !d.IsObsolete))
            .Select(r => new { r.Id, r.ReservationId, CheckInAt = r.ActualCheckInTime ?? r.CheckInTime })
            .ToListAsync(ct);
        return rows.Select(r => new StayRoomWithoutDeclaration(r.Id, r.ReservationId, r.CheckInAt)).OrderBy(x => x.ReservationId).ThenBy(x => x.ReservationRoomId).ToList();
    }

    /// <summary>
    /// Hàm làm gì: dựng truy vấn đã lọc theo <paramref name="filter"/> (luôn loại hồ sơ có <c>ErasureRequestedAt</c>). Tham số: điều kiện lọc; token huỷ.
    /// Trả về: truy vấn không theo dõi. Tác dụng phụ: không (chưa chạy CSDL); ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="filter">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Truy vấn đã lọc.</returns>
    private async Task<IQueryable<StayDeclaration>> FilteredAsync(StayDeclarationFilter filter, CancellationToken ct)
    {
        var query = (await ScopedQueryAsync(ct)).AsNoTracking().Where(x => x.ErasureRequestedAt == null);
        if (filter.Ids is { } ids)
        {
            var idList = ids.Distinct().ToList();
            query = query.Where(x => idList.Contains(x.Id));
        }

        if (filter.Statuses is { Count: > 0 } statuses)
        {
            var statusList = statuses.Distinct().ToList();
            query = query.Where(x => statusList.Contains(x.Status));
        }

        if (!filter.IncludeObsolete) query = query.Where(x => !x.IsObsolete);
        if (filter.OnlyCheckinReverted) query = query.Where(x => x.CheckinRevertedAt != null);
        if (filter.ExcludeCheckinReverted) query = query.Where(x => x.CheckinRevertedAt == null);
        if (filter.ExcludeCleared) query = query.Where(x => !x.IsPersonalDataCleared);
        if (filter.RequireComplete) query = query.Where(x => x.MissingCodes == null || x.MissingCodes == "");
        if (filter.ArrivalFrom is { } from) query = query.Where(x => x.ArrivedAt != null && x.ArrivedAt >= from);
        if (filter.ArrivalToExclusive is { } to) query = query.Where(x => x.ArrivedAt != null && x.ArrivedAt < to);
        if (filter.ExportId is { } exportId) query = query.Where(x => x.LastExportId == exportId);
        if (filter.NoGuestOnly) query = query.Where(x => x.CustomerId == null);
        if (filter.NationalityIds is { } nationalityIds)
        {
            var nationalityList = nationalityIds.Distinct().ToList();
            query = query.Where(x => x.CustomerId != null && x.NationalityId != null && nationalityList.Contains(x.NationalityId.Value));
        }

        if (!string.IsNullOrEmpty(filter.Keyword))
        {
            var keyword = filter.Keyword;
            var reservations = Other<Reservation>();
            query = query.Where(x => (x.FullName != null && !x.IsPersonalDataCleared && x.FullName.Contains(keyword))
                                     || reservations.Any(r => r.Id == x.ReservationId && r.BookingReference.Contains(keyword)));
        }

        return query;
    }

    /// <summary>Hàm làm gì: sắp thứ tự theo cột đã kiểm hoặc mặc định (dòng thiếu khách trước, giờ đến tăng, Id). Tham số: truy vấn; điều kiện lọc. Trả về: truy vấn đã sắp. Tác dụng phụ: không.</summary>
    /// <param name="query">Truy vấn đã lọc.</param>
    /// <param name="filter">Điều kiện (cột + chiều sắp).</param>
    /// <returns>Truy vấn đã sắp.</returns>
    private static IQueryable<StayDeclaration> Ordered(IQueryable<StayDeclaration> query, StayDeclarationFilter filter)
    {
        if (!string.IsNullOrEmpty(filter.SortBy)) return query.OrderByDynamic(filter.SortBy, filter.Ascending).ThenBy(x => x.Id);
        return filter.NewestFirst
            ? query.OrderByDescending(x => x.ArrivedAt).ThenByDescending(x => x.Id)
            : query.OrderBy(x => x.CustomerId == null ? 0 : 1).ThenBy(x => x.ArrivedAt).ThenBy(x => x.Id);
    }
}

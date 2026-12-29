using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Hạn khai báo / quá hạn tính TẠI CSDL (A-130 mục 5; F-07-04 R-07-04-4…11, 13…15, 21) — thay việc nạp toàn bộ hồ sơ lên máy chủ. Hai danh sách quốc tịch (nội tệ / còn lại) do người gọi đưa vào
/// (quốc tịch nằm ở lõi, không nối được trong truy vấn PMS). Chỉ dùng phép tính giờ dịch được ở cả SQL Server và SQLite (DATEADD / DATEPART — không cộng phút vào kiểu <c>date</c>).
/// </summary>
public partial class StayDeclarationRepository
{
    /// <inheritdoc />
    public async Task<(List<StayDeclarationDeadlineRow> Items, int Total)> SearchByDeadlineAsync(StayDeclarationFilter filter, DeclarationDeadlineQuery deadline, byte state, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(deadline);
        var now = deadline.Now;
        var query = WithDeadline(await FilteredAsync(filter, ct), deadline);
        query = state switch
        {
            0 => query.Where(y => y.Deadline != null && y.Deadline < now && !y.Exempt),
            1 => query.Where(y => y.Deadline != null && (y.Deadline >= now || y.Exempt)),
            2 => query.Where(y => y.Deadline == null),
            _ => query,
        };
        var total = await query.CountAsync(ct);
        var page = Math.Max(pageIndex, 1);
        // ListStandard.ValidateSortBy giữ nguyên chữ FE gửi (arrivedAt · fullName · status) ⇒ so không phân biệt hoa thường.
        var ordered = filter.SortBy?.ToUpperInvariant() switch
        {
            "ARRIVEDAT" => filter.Ascending ? query.OrderBy(y => y.Row.ArrivedAt) : query.OrderByDescending(y => y.Row.ArrivedAt),
            "FULLNAME" => filter.Ascending ? query.OrderBy(y => y.Row.FullName) : query.OrderByDescending(y => y.Row.FullName),
            "STATUS" => filter.Ascending ? query.OrderBy(y => y.Row.Status) : query.OrderByDescending(y => y.Row.Status),
            "ID" => filter.Ascending ? query.OrderBy(y => y.Row.Id) : query.OrderByDescending(y => y.Row.Id),
            // hạn cũ nhất trước (R-07-04-14); cùng hạn thì đến trước xếp trước. So hạn tới PHÚT: hạn tính tại CSDL còn giữ phần lẻ của giây (datetime2) nên so thẳng sẽ xếp «cùng hạn» theo phần lẻ đó.
            _ => query.OrderBy(y => y.Deadline == null ? 1 : 0).ThenBy(y => y.Deadline!.Value.Date).ThenBy(y => y.Deadline!.Value.Hour).ThenBy(y => y.Deadline!.Value.Minute).ThenBy(y => y.Row.ArrivedAt),
        };
        var items = await ordered.ThenBy(y => y.Row.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<Dictionary<EStayDeclarationStatus, int>> CountByStatusOverdueAsync(StayDeclarationFilter filter, DeclarationDeadlineQuery deadline, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(deadline);
        var now = deadline.Now;
        var counts = await WithDeadline(await FilteredAsync(filter, ct), deadline)
            .Where(y => y.Deadline != null && y.Deadline < now && !y.Exempt)
            .GroupBy(y => y.Row.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(ct);
        return counts.ToDictionary(x => x.Key, x => x.Count);
    }

    /// <inheritdoc />
    public async Task<StayDeclarationOverdueCounts> CountOverdueAsync(StayDeclarationFilter filter, DeclarationDeadlineQuery deadline, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(deadline);
        var now = deadline.Now;
        var query = WithDeadline(await FilteredAsync(filter, ct), deadline);
        var overdue = query.Where(y => y.Deadline != null && y.Deadline < now && !y.Exempt);
        return new StayDeclarationOverdueCounts(
            await overdue.CountAsync(y => y.Kind == 0, ct),
            await overdue.CountAsync(y => y.Kind == 1, ct),
            await overdue.CountAsync(y => y.Kind == 2, ct),
            await query.CountAsync(y => y.Deadline == null, ct));
    }

    /// <inheritdoc />
    public async Task<List<StayDeclarationDueRow>> ListDueAsync(StayDeclarationFilter filter, DeclarationDeadlineQuery deadline, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(deadline);
        var rows = await WithDeadline(await FilteredAsync(filter, ct), deadline)
            .Where(y => !y.Exempt)
            .Select(y => new { y.Row.ReservationRoomId, HasGuest = y.Row.CustomerId != null, y.Deadline })
            .ToListAsync(ct);
        return rows.ConvertAll(x => new StayDeclarationDueRow(x.ReservationRoomId, x.HasGuest, true, x.Deadline));
    }

    /// <summary>
    /// Hàm làm gì: chiếu hồ sơ kèm hạn tính tại CSDL. Việt Nam: phút-trong-ngày của mốc ≤ giờ hạn ⇒ cùng ngày lúc giờ hạn, ngược lại hôm sau lúc giờ hạn sáng; nước ngoài: mốc + số giờ; dòng thiếu khách: hạn sớm hơn;
    /// quốc tịch ngoài hai danh sách hoặc mốc trống ⇒ chưa xác định. Miễn quá hạn: tick không giấy tờ + mã thiếu đúng <c>THIEU_GIAY_TO</c> + phòng-đơn Checkout. Tham số: truy vấn đã lọc; tham số hạn. Trả về: truy vấn chiếu. Tác dụng phụ: không.
    /// </summary>
    /// <param name="query">Truy vấn hồ sơ đã lọc.</param>
    /// <param name="p">Tham số hạn.</param>
    /// <returns>Truy vấn chiếu có hạn.</returns>
    private IQueryable<StayDeclarationDeadlineRow> WithDeadline(IQueryable<StayDeclaration> query, DeclarationDeadlineQuery p)
    {
        var domestic = p.DomesticIds.Distinct().ToList();
        var foreign = p.ForeignIds.Distinct().ToList();
        var cut = p.CutoffMinutes;
        var nextDay = 1440 + p.NextDayMinutes;
        var hours = p.ForeignHours;
        var rooms = Other<ReservationRoom>();
        return query
            .Select(x => new StayDeclarationDeadlineRow
            {
                Row = x,
                Domestic = x.DeadlineBasisAt == null ? null
                    : (x.DeadlineBasisAt.Value.Hour * 60 + x.DeadlineBasisAt.Value.Minute < cut
                       || (x.DeadlineBasisAt.Value.Hour * 60 + x.DeadlineBasisAt.Value.Minute == cut && x.DeadlineBasisAt.Value.Second == 0))
                        ? x.DeadlineBasisAt.Value.AddMinutes(cut - (x.DeadlineBasisAt.Value.Hour * 60 + x.DeadlineBasisAt.Value.Minute)).AddSeconds(-x.DeadlineBasisAt.Value.Second)
                        : x.DeadlineBasisAt.Value.AddMinutes(nextDay - (x.DeadlineBasisAt.Value.Hour * 60 + x.DeadlineBasisAt.Value.Minute)).AddSeconds(-x.DeadlineBasisAt.Value.Second),
                Foreign = x.DeadlineBasisAt == null ? null : x.DeadlineBasisAt.Value.AddHours(hours),
                Kind = x.CustomerId == null ? 2
                    : x.NationalityId != null && domestic.Contains(x.NationalityId.Value) ? 0
                    : x.NationalityId != null && foreign.Contains(x.NationalityId.Value) ? 1
                    : 3,
                Exempt = x.NoIdDocument && x.MissingCodes == "THIEU_GIAY_TO" && rooms.Any(r => r.Id == x.ReservationRoomId && r.Status == EReservationRoomStatus.Checkout),
            })
            .Select(y => new StayDeclarationDeadlineRow
            {
                Row = y.Row,
                Domestic = y.Domestic,
                Foreign = y.Foreign,
                Kind = y.Kind,
                Exempt = y.Exempt,
                Deadline = y.Kind == 0 ? y.Domestic : y.Kind == 1 ? y.Foreign : y.Kind == 2 ? (y.Domestic < y.Foreign ? y.Domestic : y.Foreign) : null,
            });
    }
}

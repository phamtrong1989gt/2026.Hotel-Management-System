using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// <see cref="IShiftAuditQueries"/>: truy vấn gom ở CSDL cho kiểm NA-12 / NA-13 của MOD-10 (F-10-07; A-123(3)). Xuất phát từ <c>ScopedQueryAsync</c> (ca của khách sạn request) và nối với bảng
/// Transaction / ShiftCashMovement / ShiftOpeningEdit qua <c>Set</c> của context — bộ lọc H1 của các entity đó vẫn áp, thêm điều kiện <c>HotelId</c> tường minh; chỉ đọc (<c>AsNoTracking</c>).
/// </summary>
public partial class ShiftRepository : IShiftAuditQueries
{
    /// <inheritdoc />
    public async Task<List<ShiftLinkIssueRow>> TransactionLinkIssuesAsync(DateTime day, CancellationToken ct = default)
    {
        var hotelId = await RequireLockHotelAsync(ct);
        var shifts = (await ScopedQueryAsync(ct)).AsNoTracking();
        var from = day.Date;
        var next = from.AddDays(1);
        var transactions = _context.Set<Transaction>().AsNoTracking().Where(t => t.HotelId == hotelId && t.DateSystem >= from && t.DateSystem < next && t.ShiftId != null && t.PostMode != FolioRules.PostModeSplit);   // hotel-scope-ok: bộ lọc H1 của Transaction + HotelId tường minh; chỉ đọc (NA-12)

        var query =
            from t in transactions
            join s in shifts on t.ShiftId equals (int?)s.Id into found
            from s in found.DefaultIfEmpty()
            where s == null || (s.Status == EShiftStatus.Closed && s.ClosedAt != null && t.CreatedDate > s.ClosedAt) || t.CreatedUser != s.UserId
            orderby t.ReservationId, t.CreatedDate, t.Id
            select new
            {
                t.Id, t.ReservationId, ShiftId = t.ShiftId!.Value, t.CreatedUser, t.CreatedDate, Found = s != null,
                Owner = s == null ? (int?)null : s.UserId,
                ClosedAt = s == null ? null : s.ClosedAt,
                Wrong = s == null || (s.Status == EShiftStatus.Closed && s.ClosedAt != null && t.CreatedDate > s.ClosedAt),
            };
        var rows = await query.ToListAsync(ct);
        return rows.Select(x => new ShiftLinkIssueRow(x.Id, x.ShiftId, x.CreatedUser, x.CreatedDate, x.Found, x.Owner, x.ClosedAt, x.Wrong, x.Owner is { } owner && x.CreatedUser != owner, x.ReservationId)).ToList();
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, ShiftCashSums>> CashByShiftAsync(int[] shiftIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(shiftIds);
        var hotelId = await RequireLockHotelAsync(ct);
        if (shiftIds.Length == 0) return [];
        // Cùng luật TransactionCashReader (R-10-05-17): chỉ IsCash + HasRealCash; thu = |Σ Total âm| (= Σ −Total của dòng âm), chi = Σ Total dương.
        var rows = await _context.Set<Transaction>().AsNoTracking()   // hotel-scope-ok: bộ lọc H1 của Transaction + HotelId tường minh; chỉ đọc (NA-13)
            .Where(t => t.HotelId == hotelId && t.ShiftId != null && shiftIds.Contains(t.ShiftId.Value) && t.IsCash && t.HasRealCash && t.ReferentType != FolioRules.ReferentSplit)
            .GroupBy(t => t.ShiftId!.Value)
            .Select(g => new { ShiftId = g.Key, CashIn = g.Sum(t => t.Total < 0 ? -t.Total : 0m), CashOut = g.Sum(t => t.Total > 0 ? t.Total : 0m) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.ShiftId, x => new ShiftCashSums(x.CashIn, x.CashOut));
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, ShiftMovementSums>> MovementTotalsAsync(int[] shiftIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(shiftIds);
        var hotelId = await RequireLockHotelAsync(ct);
        if (shiftIds.Length == 0) return [];
        var movements = _context.Set<ShiftCashMovement>().AsNoTracking().Where(m => m.HotelId == hotelId);   // hotel-scope-ok: bộ lọc H1 của ShiftCashMovement + HotelId tường minh; chỉ đọc (NA-13)
        var drops = await movements.Where(ShiftMovementTotals.Drop(shiftIds)).GroupBy(m => m.ShiftId).Select(g => new { ShiftId = g.Key, Total = g.Sum(m => m.Amount) }).ToListAsync(ct);
        var payouts = await movements.Where(ShiftMovementTotals.Payout(shiftIds)).GroupBy(m => m.ShiftId).Select(g => new { ShiftId = g.Key, Total = g.Sum(m => m.Amount) }).ToListAsync(ct);
        var drop = drops.ToDictionary(x => x.ShiftId, x => x.Total);
        var payout = payouts.ToDictionary(x => x.ShiftId, x => x.Total);
        return drop.Keys.Union(payout.Keys).ToDictionary(id => id, id => new ShiftMovementSums(drop.GetValueOrDefault(id), payout.GetValueOrDefault(id)));
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> LateRecordCountsAsync(int[] shiftIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(shiftIds);
        var hotelId = await RequireLockHotelAsync(ct);
        if (shiftIds.Length == 0) return [];
        var shifts = (await ScopedQueryAsync(ct)).AsNoTracking().Where(s => shiftIds.Contains(s.Id) && s.FirstCountedAt != null);
        var movements = _context.Set<ShiftCashMovement>().AsNoTracking().Where(m => m.HotelId == hotelId);   // hotel-scope-ok: bộ lọc H1 của ShiftCashMovement + HotelId tường minh; chỉ đọc (NA-13 c1)
        var edits = _context.Set<ShiftOpeningEdit>().AsNoTracking().Where(e => e.HotelId == hotelId);   // hotel-scope-ok: bộ lọc H1 của ShiftOpeningEdit + HotelId tường minh; chỉ đọc (NA-13 c1)

        var lateMovements = await (
                from m in movements
                join s in shifts on m.ShiftId equals s.Id
                where m.CreatedDate > s.FirstCountedAt || (m.IsVoided && m.UpdatedDate > s.FirstCountedAt)
                group m by m.ShiftId into g
                select new { ShiftId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var lateEdits = await (
                from e in edits
                join s in shifts on e.ShiftId equals s.Id
                where e.CreatedDate > s.FirstCountedAt
                group e by e.ShiftId into g
                select new { ShiftId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        return lateMovements.Concat(lateEdits).GroupBy(x => x.ShiftId).ToDictionary(g => g.Key, g => g.Sum(x => x.Count));
    }
}

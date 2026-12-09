using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository có phạm vi khách sạn của <see cref="NightAuditLog"/> (H1; MOD-11 · F-11-02 / 03 / 04) — CHỈ GHI THÊM; mặc định đóng ghi hẹp khách sạn mới.</summary>
public class NightAuditLogRepository : HotelScopedRepository<NightAuditLog, INightAuditLogRepository>, INightAuditLogRepository
{
    private const int CloseReopenWindow = 200;

    /// <summary>Hàm làm gì: dựng repository. Tham số: <paramref name="context"/> — DbContext; <paramref name="cache"/> — bộ nhớ đệm; <paramref name="hotelContext"/> — ngữ cảnh khách sạn H1. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="context">DbContext.</param>
    /// <param name="cache">Bộ nhớ đệm.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    public NightAuditLogRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<NightAuditLog?> GetLatestAsync(CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-11-02-14 / R-11-02-44: đi từ dòng Close / Reopen MỚI NHẤT về trước, mỗi Reopen «che» đúng một Close liền trước nó; SetDate bị bỏ qua.</remarks>
    public async Task<NightAuditLog?> GetLatestOpenCloseAsync(CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        var rows = await query.AsNoTracking()
            .Where(x => x.Action == ENightAuditAction.Close || x.Action == ENightAuditAction.Reopen)
            .OrderByDescending(x => x.Id)
            .Take(CloseReopenWindow)
            .ToListAsync(ct);

        var pendingReopens = 0;
        foreach (var row in rows)
        {
            if (row.Action == ENightAuditAction.Reopen)
            {
                pendingReopens++;
                continue;
            }

            if (pendingReopens == 0)
                return row;
            pendingReopens--;
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<NightAuditLog?> GetLatestCloseBeforeAsync(DateTime date, CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        var day = date.Date;
        return await query.AsNoTracking()
            .Where(x => x.Action == ENightAuditAction.Close && x.Date < day)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);
    }
}

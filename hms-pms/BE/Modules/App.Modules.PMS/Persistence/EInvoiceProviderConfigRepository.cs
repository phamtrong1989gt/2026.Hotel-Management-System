using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IEInvoiceProviderConfigRepository"/> — phạm vi khách sạn do <see cref="HotelScopedRepository{T,TRepo}"/> (H1). Không đặt luật nghiệp vụ.</summary>
public class EInvoiceProviderConfigRepository : HotelScopedRepository<EInvoiceProviderConfig, IEInvoiceProviderConfigRepository>, IEInvoiceProviderConfigRepository
{
    // Chiếu KHÔNG mang giá trị khoá: chỉ «ApiSecretEnc IS NOT NULL» — EF không đọc / giải mã cột (R-09-04-38).
    private static readonly Expression<Func<EInvoiceProviderConfig, EInvoiceProviderConfigRow>> ToRow = x => new EInvoiceProviderConfigRow
    {
        Id = x.Id, ProviderCode = x.ProviderCode, TemplateNo = x.TemplateNo, SeriesSymbol = x.SeriesSymbol, ApiEndpoint = x.ApiEndpoint, ApiUsername = x.ApiUsername,
        HasApiSecret = x.ApiSecret != null, IsActive = x.IsActive, EffectiveFrom = x.EffectiveFrom, EffectiveTo = x.EffectiveTo, EnvironmentLabel = x.EnvironmentLabel,
        CreatedDate = x.CreatedDate, UpdatedDate = x.UpdatedDate,
    };

    /// <summary>Hàm làm gì: dựng repository. Tham số: ngữ cảnh dữ liệu theo vai trò, cache, ngữ cảnh khách sạn. Trả về: không.</summary>
    /// <param name="context">DbContext của database Operational.</param>
    /// <param name="cache">Cache của lõi.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public EInvoiceProviderConfigRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<(List<EInvoiceProviderConfigRow> Rows, int Total)> GetPageAsync(int pageIndex, int pageSize, CancellationToken ct = default)
    {
        var query = (await ScopedQueryAsync(ct)).AsNoTracking();
        var total = await query.CountAsync(ct);
        var skip = (Math.Max(pageIndex, 1) - 1) * (long)pageSize;
        if (skip >= total)
            return ([], total);

        var rows = await query.OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id).Skip((int)skip).Take(pageSize).Select(ToRow).ToListAsync(ct);
        return (rows, total);
    }

    /// <inheritdoc />
    public async Task<List<EInvoiceProviderConfigRow>> GetRowsAsync(CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).AsNoTracking().Select(ToRow).ToListAsync(ct);

    /// <inheritdoc />
    public async Task<EInvoiceProviderConfigRow?> GetRowAsync(int id, CancellationToken ct = default)
    {
        // ExistsAsync của lớp nền ném 403 khi bản ghi thuộc khách sạn khác (đọc theo Id).
        if (!await ExistsAsync(id, ct))
            return null;
        return await (await ScopedQueryAsync(ct)).AsNoTracking().Where(x => x.Id == id).Select(ToRow).FirstOrDefaultAsync(ct);
    }
}

using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IEInvoiceRepository"/> (H1). Chỉ đọc chiếu.</summary>
public class EInvoiceRepository : HotelScopedRepository<EInvoice, IEInvoiceRepository>, IEInvoiceRepository
{
    /// <summary>Hàm làm gì: dựng repository. Tham số: ngữ cảnh dữ liệu theo vai trò, cache, ngữ cảnh khách sạn. Trả về: không.</summary>
    /// <param name="context">DbContext của database Operational.</param>
    /// <param name="cache">Cache của lõi.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public EInvoiceRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountByProviderConfigAsync(IReadOnlyCollection<int> providerConfigIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(providerConfigIds);
        var ids = providerConfigIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.ProviderConfigId != null && ids.Contains(x.ProviderConfigId!.Value))
            .CountByKeyAsync(x => x.ProviderConfigId!.Value, ct);
    }

    /// <inheritdoc />
    public async Task<EInvoiceUnissuedSummary> GetSignedUnissuedAsync(int take, CancellationToken ct = default)
    {
        var query = (await ScopedQueryAsync(ct)).AsNoTracking().Where(x => x.Status == EInvoiceStatus.Signed && x.InvoiceNumber == null);
        var total = await query.CountAsync(ct);
        var ids = total == 0 ? new List<int>() : await query.OrderBy(x => x.Id).Select(x => x.Id).Take(take).ToListAsync(ct);
        return new EInvoiceUnissuedSummary(total, ids);
    }
}

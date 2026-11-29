using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IEInvoiceProviderConfigValueRepository"/> (H1).</summary>
public class EInvoiceProviderConfigValueRepository : HotelScopedRepository<EInvoiceProviderConfigValue, IEInvoiceProviderConfigValueRepository>, IEInvoiceProviderConfigValueRepository
{
    /// <summary>Hàm làm gì: dựng repository. Tham số: ngữ cảnh dữ liệu theo vai trò, cache, ngữ cảnh khách sạn. Trả về: không.</summary>
    /// <param name="context">DbContext của database Operational.</param>
    /// <param name="cache">Cache của lõi.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public EInvoiceProviderConfigValueRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<List<EInvoiceProviderKeyState>> GetKeyStatesAsync(int providerConfigId, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).AsNoTracking()
            .Where(x => x.ProviderConfigId == providerConfigId)
            .Select(x => new EInvoiceProviderKeyState(x.KeyName, x.Value != null))
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task<List<EInvoiceProviderConfigValue>> GetTrackedByConfigAsync(int providerConfigId, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Where(x => x.ProviderConfigId == providerConfigId).ToListAsync(ct);
}

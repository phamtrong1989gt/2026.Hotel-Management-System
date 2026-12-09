using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IEInvoiceProviderRefRepository"/> (H1) — kế thừa <see cref="HotelScopedRepository{T, TRepo}"/>.</summary>
public class EInvoiceProviderRefRepository : HotelScopedRepository<EInvoiceProviderRef, IEInvoiceProviderRefRepository>, IEInvoiceProviderRefRepository
{
    /// <summary>Hàm làm gì: dựng repository. Tham số: ngữ cảnh dữ liệu theo vai trò, cache, ngữ cảnh khách sạn. Trả về: không.</summary>
    /// <param name="context">DbContext của database Operational.</param>
    /// <param name="cache">Cache của lõi.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public EInvoiceProviderRefRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}

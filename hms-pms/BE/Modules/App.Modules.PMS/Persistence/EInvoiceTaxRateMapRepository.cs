using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IEInvoiceTaxRateMapRepository"/> — phạm vi khách sạn do <see cref="HotelScopedRepository{T,TRepo}"/> (H1). Không đặt luật nghiệp vụ.</summary>
public class EInvoiceTaxRateMapRepository : HotelScopedRepository<EInvoiceTaxRateMap, IEInvoiceTaxRateMapRepository>, IEInvoiceTaxRateMapRepository
{
    /// <summary>Hàm làm gì: dựng repository. Tham số: ngữ cảnh dữ liệu theo vai trò, cache, ngữ cảnh khách sạn. Trả về: không.</summary>
    /// <param name="context">DbContext của database Operational.</param>
    /// <param name="cache">Cache của lõi.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public EInvoiceTaxRateMapRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}

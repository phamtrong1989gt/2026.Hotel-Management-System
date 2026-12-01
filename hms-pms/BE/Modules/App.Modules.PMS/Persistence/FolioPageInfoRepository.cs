using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IFolioPageInfoRepository"/>: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn — H1, A-84); KHÔNG ghi đè <c>AllowNewHotelWrites</c> / <c>AllowSharedWrites</c>; không cache danh mục.</summary>
public class FolioPageInfoRepository : HotelScopedRepository<FolioPageInfo, IFolioPageInfoRepository>, IFolioPageInfoRepository
{
    /// <summary>Khởi tạo repository trên context Operational.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public FolioPageInfoRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}

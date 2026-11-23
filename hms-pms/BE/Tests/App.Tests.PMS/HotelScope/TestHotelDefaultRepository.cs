using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Repository thử cho <see cref="TestHotelEntity"/> KHÔNG override <c>AllowNewHotelWrites</c> — đóng vai «mọi repository có phạm vi KHÁC repository của <c>TaxAndServiceCharge</c> / <c>Warehouse</c>» (H1b vòng hai, minor 2):
/// cài <c>ICrossHotelWriteRepository&lt;T&gt;</c> (lớp nền cài cho mọi repository có phạm vi) nhưng đường ghi hẹp MẶC ĐỊNH ĐÓNG.
/// </summary>
public sealed class TestHotelDefaultRepository : HotelScopedRepository<TestHotelEntity, ITestHotelRepository>, ITestHotelRepository
{
    /// <summary>Tạo repository thử.</summary>
    /// <param name="context">DbContext thử.</param>
    /// <param name="cache">Bộ nhớ đệm.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TestHotelDefaultRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}

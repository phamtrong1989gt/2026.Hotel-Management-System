using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.HotelScope;

/// <summary>Repository thử dạng chung / riêng, MẶC ĐỊNH chặn ghi vào mẫu chung (<c>AllowSharedWrites</c> = false).</summary>
public sealed class TestSharedRepository : HotelScopedRepository<TestSharedEntity, ITestSharedRepository>, ITestSharedRepository
{
    /// <summary>Tạo repository thử.</summary>
    /// <param name="context">DbContext thử.</param>
    /// <param name="cache">Bộ nhớ đệm.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TestSharedRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}

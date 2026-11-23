using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.HotelScope;

/// <summary>Như <see cref="TestSharedRepository"/> nhưng BẬT <c>AllowSharedWrites</c> (cách lớp con của MOD-14 sẽ mở quyền ghi mẫu chung khi dev chốt).</summary>
public sealed class TestSharedWritableRepository : HotelScopedRepository<TestSharedEntity, ITestSharedRepository>, ITestSharedRepository
{
    /// <summary>Tạo repository thử.</summary>
    /// <param name="context">DbContext thử.</param>
    /// <param name="cache">Bộ nhớ đệm.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TestSharedWritableRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    protected override bool AllowSharedWrites => true;

    /// <summary>Bật đường ghi khách sạn mới để chứng minh entity dạng chung vẫn bị <c>NotSupportedException</c> vì sai DẠNG (không phải vì chưa bật).</summary>
    protected override bool AllowNewHotelWrites => true;
}

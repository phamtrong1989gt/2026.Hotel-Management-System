using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.HotelScope;

/// <summary>Repository thử cho entity có phạm vi + bộ lọc xoá mềm «SoftDelete» — chứng minh các thăm dò / đọc chéo của repository chỉ gỡ ĐÚNG bộ lọc phạm vi khách sạn, không gỡ bộ lọc xoá mềm.</summary>
public sealed class TestSoftDeleteRepository : HotelScopedRepository<TestSoftDeleteEntity, ITestSoftDeleteRepository>, ITestSoftDeleteRepository
{
    /// <summary>Tạo repository thử.</summary>
    /// <param name="context">DbContext thử.</param>
    /// <param name="cache">Bộ nhớ đệm.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TestSoftDeleteRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <summary>Đóng vai repository của <c>Warehouse</c> — một repository được bật đường ghi hẹp khách sạn mới (H1b; repository thật được bật: <c>TaxAndServiceCharge</c>, <c>Warehouse</c>, <c>TimeSystem</c>).</summary>
    protected override bool AllowNewHotelWrites => true;
}

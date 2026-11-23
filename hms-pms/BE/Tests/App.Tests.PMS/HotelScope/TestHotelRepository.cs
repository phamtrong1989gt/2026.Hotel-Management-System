using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.HotelScope;

/// <summary>Repository thử kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> đúng như repository của module sẽ làm (constructor nhận thêm <see cref="IHotelContext"/>).</summary>
public sealed class TestHotelRepository : HotelScopedRepository<TestHotelEntity, ITestHotelRepository>, ITestHotelRepository
{
    /// <summary>Tạo repository thử.</summary>
    /// <param name="context">DbContext thử.</param>
    /// <param name="cache">Bộ nhớ đệm.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TestHotelRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <summary>Đóng vai repository của <c>TaxAndServiceCharge</c> — được bật đường ghi hẹp K77 (H1b), như repository thật của entity đó sẽ override.</summary>
    protected override bool AllowNewHotelWrites => true;

    /// <summary>Truy vấn RIÊNG của lớp con (đếm theo tên) đi qua <c>ScopedQueryAsync</c> — cách đúng để viết truy vấn ngoài hàm chuẩn.</summary>
    /// <param name="namePrefix">Tiền tố tên.</param>
    /// <returns>Số bản ghi của khách sạn đang chọn có tên bắt đầu bằng <paramref name="namePrefix"/>.</returns>
    public async Task<int> CountByNamePrefixAsync(string namePrefix)
        => await (await ScopedQueryAsync()).CountAsync(x => x.Name.StartsWith(namePrefix));
}

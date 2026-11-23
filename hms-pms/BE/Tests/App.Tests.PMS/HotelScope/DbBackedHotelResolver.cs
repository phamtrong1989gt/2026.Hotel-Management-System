using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// <see cref="IHotelResolver"/> thử đọc bảng «đơn vị → khách sạn» bằng CHÍNH DbContext của request (cố ý — kịch bản xấu nhất mà review nêu: bản thật của module Hotel đọc bảng <c>Hotel</c> bằng <c>OperationalContext</c> của request).
/// Dùng để chứng minh phân giải BẤT ĐỒNG BỘ ở đầu action (<c>PrefetchAsync</c>) tránh «second operation» / treo khi EF cần giá trị khách sạn ở bước lấy tham số. Bản THẬT KHÔNG được làm vậy (xem <see cref="IHotelResolver"/>).
/// </summary>
public sealed class DbBackedHotelResolver : IHotelResolver
{
    private readonly Func<DbContext> _context;
    private int _calls;

    /// <summary>Tạo resolver trên context của request (trì hoãn — context được tạo sau ngữ cảnh khách sạn).</summary>
    /// <param name="context">Hàm trả DbContext của request.</param>
    public DbBackedHotelResolver(Func<DbContext> context) => _context = context;

    /// <summary>Số lần được gọi.</summary>
    public int Calls => Volatile.Read(ref _calls);

    /// <inheritdoc />
    public async Task<int?> ResolveHotelIdAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _calls);
        return await _context().Set<TestHotelMapEntity>().Where(x => x.DepartmentId == departmentId).Select(x => (int?)x.HotelId).FirstOrDefaultAsync(cancellationToken);
    }
}

using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITimeSystemRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public partial class TimeSystemRepository : HotelScopedRepository<TimeSystem, ITimeSystemRepository>, ITimeSystemRepository
{
    private readonly IHotelContext _lockHotelContext;

    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TimeSystemRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
        _lockHotelContext = hotelContext;   // khoá hàng TX-08 (TimeSystemRepository.Locks.cs — MOD-11 đợt 2)
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Bên nhận EV-18 (MOD-11) tạo dòng ngày hệ thống cho khách sạn MỚI trong giao dịch K77 — mặc định đóng ở lớp nền, mở riêng ở đây (H1b; R-11-01-3).</remarks>
    protected override bool AllowNewHotelWrites => true;

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); ép <c>DateTime?</c> để khách sạn chưa có dòng trả <c>null</c> thay vì ném lỗi.</remarks>
    public async Task<DateTime?> GetBusinessDateAsync(CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Select(x => (DateTime?)x.Date).FirstOrDefaultAsync(ct);
    }
}

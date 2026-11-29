using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IHotelServiceBindingRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public class HotelServiceBindingRepository : HotelScopedRepository<HotelServiceBinding, IHotelServiceBindingRepository>, IHotelServiceBindingRepository
{
    /// <inheritdoc />
    /// <remarks>[Rule] Bên nhận EV-18 <c>HotelDefaultsHotelCreatedHandler</c> nạp bộ danh mục chuẩn cho khách sạn MỚI trong giao dịch K77 — mặc định đóng ở lớp nền, mở riêng ở đây (H1b, A-107; gate HotelScopeArchitectureTests ràng theo cặp người gọi → đích).</remarks>
    protected override bool AllowNewHotelWrites => true;

    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public HotelServiceBindingRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request), lọc <c>ServiceId IN (…)</c> (chỉ mục duy nhất <c>(HotelId, ServiceId)</c>); danh sách Id rỗng ⇒ không truy vấn nhưng vẫn kiểm ngữ cảnh khách sạn.</remarks>
    public async Task<List<HotelServiceBinding>> GetByServiceIdsAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);
        var ids = serviceIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];
        return await query.AsNoTracking().Where(x => ids.Contains(x.ServiceId)).ToListAsync(ct);
    }
}

using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bản THẬT của <see cref="IHotelResolver"/> (module Hotel #7, A-83; thay <c>NotConfiguredHotelResolver</c> bằng đăng ký DI đè): <c>HotelId</c> = <c>Hotel.Id</c> của hàng có <c>Hotel.DepartmentMappingId</c> = Id đơn vị (R-02-01-6).
/// <para><b>Ràng buộc H1 (đủ):</b> đọc bằng <see cref="HotelLookupDbContext"/> RIÊNG (qua <c>IDbContextFactory</c>, mỗi lần một thể hiện) — KHÔNG <c>OperationalContext</c> của request, KHÔNG entity có phạm vi (nếu không: vòng lặp bộ lọc / «second operation»).
/// Cache theo đơn vị ≤ 5 phút (<see cref="HotelResolverCache"/>), xoá bởi K77 và khi đổi Code / <c>DepartmentMappingId</c>; đơn vị CHƯA gán khách sạn ⇒ <c>null</c> (và được nhớ — mọi entity có phạm vi bị chặn cho tới khi gán). Lỗi hạ tầng (CSDL) ⇒ ĐỂ NÉM
/// (H1 đổi thành <c>HotelResolveFailedException</c> / <c>HOTEL_RESOLVE_FAILED</c>) và KHÔNG nhớ gì.</para>
/// </summary>
public sealed class HotelResolver : IHotelResolver
{
    private readonly IDbContextFactory<HotelLookupDbContext> _factory;
    private readonly HotelResolverCache _cache;

    /// <summary>
    /// Hàm làm gì: khởi tạo resolver. Tham số: <paramref name="factory"/> — nhà máy context RIÊNG (host đăng ký cùng chuỗi kết nối Operational); <paramref name="cache"/> — bộ nhớ đệm theo đơn vị (singleton). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="factory">Nhà máy <see cref="HotelLookupDbContext"/>.</param>
    /// <param name="cache">Bộ nhớ đệm «đơn vị → khách sạn».</param>
    public HotelResolver(IDbContextFactory<HotelLookupDbContext> factory, HotelResolverCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Đơn vị ≤ 0 ⇒ <c>null</c> (không chạm CSDL). Không lọc theo <c>Hotel.Status</c>: khách sạn Ngừng sử dụng vẫn là khách sạn của đơn vị đó (báo cáo vẫn xem được dữ liệu cũ — R-02-01-39) [AI-PROPOSED].
    /// [Side-effect] Một lần đọc CSDL khi cache trượt; chỉ nhớ kết quả khi đơn vị không bị xoá cache giữa lúc đọc (số phiên). Huỷ / lỗi CSDL ⇒ ném, không nhớ.
    /// </remarks>
    public async Task<int?> ResolveHotelIdAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        if (departmentId <= 0) return null;
        if (_cache.TryGet(departmentId, out var cached)) return cached;

        var generation = _cache.Generation(departmentId);
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        var hotelId = await db.Set<Hotel>().AsNoTracking()
            .Where(x => x.DepartmentMappingId == departmentId)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        _cache.Set(departmentId, hotelId, generation);
        return hotelId;
    }
}

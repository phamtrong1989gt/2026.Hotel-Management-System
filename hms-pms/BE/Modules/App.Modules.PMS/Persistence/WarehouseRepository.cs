using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IWarehouseRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1) và BẬT đường ghi hẹp cho khách sạn mới
/// (<see cref="AllowNewHotelWrites"/> = <c>true</c> — H1b, A-86 ◐): cùng <c>TaxAndServiceChargeRepository</c> (K77) và <c>TimeSystemRepository</c> (bên nhận EV-18, A-95) là ba repository được bật (gate <c>HotelScopeArchitectureTests</c>).
/// </summary>
public class WarehouseRepository : HotelScopedRepository<Warehouse, IWarehouseRepository>, IWarehouseRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public WarehouseRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K77 (module Hotel #7) tạo Kho chính cho khách sạn MỚI — mặc định đóng ở lớp nền, mở riêng ở đây (H1b).</remarks>
    protected override bool AllowNewHotelWrites => true;

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) rồi dùng <c>CountByKeyAsync</c> của lõi (một câu GROUP BY, không nạp dòng vào bộ nhớ); cột <c>IsActive</c> là bit NOT NULL nên khoá không NULL. Hàm đọc thuần — KHÔNG đụng đường ghi hẹp H1b ở trên.</remarks>
    public async Task<Dictionary<bool, int>> CountByIsActiveAsync(Expression<Func<Warehouse, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.IsActive, ct);
    }
}

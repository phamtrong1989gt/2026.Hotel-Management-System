using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITaxAndServiceChargeRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1) và BẬT đường ghi hẹp cho khách sạn mới
/// (<see cref="AllowNewHotelWrites"/> = <c>true</c> — H1b, A-86 ◐): đường ghi hẹp bật cho <c>TaxAndServiceCharge</c> và <c>Warehouse</c> (K77) cùng <c>TimeSystem</c> (bên nhận EV-18 trong chính giao dịch K77, A-95) — gate <c>HotelScopeArchitectureTests</c> ràng theo cặp người gọi ↔ đích.
/// </summary>
public class TaxAndServiceChargeRepository : HotelScopedRepository<TaxAndServiceCharge, ITaxAndServiceChargeRepository>, ITaxAndServiceChargeRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TaxAndServiceChargeRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K77 (module Hotel #7) ghi ba dòng mức thuế phí cho khách sạn MỚI — mặc định đóng ở lớp nền, mở riêng ở đây (H1b).</remarks>
    protected override bool AllowNewHotelWrites => true;

    /// <inheritdoc />
    /// <remarks>[Rule] Đọc qua <c>ScopedQueryAsync</c> ⇒ chỉ mức của khách sạn đang làm việc (H1); không ghi.</remarks>
    public async Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<TaxAndServiceCharge, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.Status, ct);
    }
}

using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IGuestClassRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1, A-84, A-97; đăng ký bằng <c>AddRoutedRepository</c>);
/// hàm đọc chéo <c>GetAllFromHotelAsync</c> do lớp nền cài sẵn (đường tường minh — không nới bộ lọc mặc định). CHỈ ghi đè <c>AllowNewHotelWrites</c> (H1b, A-107: bên nhận EV-18 nạp bộ chuẩn cho khách sạn MỚI); KHÔNG ghi đè <c>AllowSharedWrites</c>.
/// Phụ thuộc: <see cref="DbContext"/> của vai trò Operational (<c>OperationalContext</c>), <see cref="IMemoryCache"/>, <see cref="IHotelContext"/>.
/// </summary>
public class GuestClassRepository : HotelScopedRepository<GuestClass, IGuestClassRepository>, IGuestClassRepository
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
    public GuestClassRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) rồi dùng <c>CountByKeyAsync</c> của lõi (một câu GROUP BY, không nạp dòng vào bộ nhớ); cột <c>Status</c> là bit NOT NULL nên khoá không NULL.</remarks>
    public async Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<GuestClass, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.Status, ct);
    }
}

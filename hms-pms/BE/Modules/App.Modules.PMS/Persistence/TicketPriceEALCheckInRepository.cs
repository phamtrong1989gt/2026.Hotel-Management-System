using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITicketPriceEALCheckInRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Truy vấn đếm tham chiếu (module #10, #18)
/// và hai hàm của module phụ phí (#23): đếm theo cờ Hoạt động cho hàng chip, điều kiện tìm Tên không phân biệt hoa thường và dấu.
/// </summary>
public class TicketPriceEALCheckInRepository : HotelScopedRepository<TicketPriceEALCheckIn, ITicketPriceEALCheckInRepository>, ITicketPriceEALCheckInRepository
{
    /// <summary>Bảng so sánh không phân biệt hoa thường và dấu dùng cho tìm Tên (R-04-03-26) — của hàm chung <see cref="AccentInsensitiveSearch"/>.</summary>
    public const string NameSearchCollation = AccentInsensitiveSearch.Collation;

    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TicketPriceEALCheckInRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>RoomTypeId</c> có chỉ mục <c>IX_TicketPriceEALCheckIn_RoomTypeId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); cột NOT NULL nên khoá không NULL.</remarks>
    public async Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomTypeIds);
        var ids = roomTypeIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.RoomTypeId)).CountByKeyAsync(x => x.RoomTypeId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>PartnerGroupId</c> (chỉ mục <c>IX_*_PartnerGroupId</c>), xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request).</remarks>
    public async Task<Dictionary<int, int>> CountByPartnerGroupAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(partnerGroupIds);
        var ids = partnerGroupIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.PartnerGroupId)).CountByKeyAsync(x => x.PartnerGroupId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>IsActive</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) rồi mới áp bộ lọc của danh sách.</remarks>
    public async Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<TicketPriceEALCheckIn, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.IsActive, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dùng hàm chung <see cref="AccentInsensitiveSearch.Contains{TEntity}"/> (đổi «đ» ở cả cột lẫn từ khoá, so bằng <see cref="NameSearchCollation"/>, ký tự đặc biệt là ký tự thường). Chỉ chạy trên SQL Server.</remarks>
    public Expression<Func<TicketPriceEALCheckIn, bool>> NameContains(string keyword)
        => AccentInsensitiveSearch.Contains<TicketPriceEALCheckIn>(x => x.Name, keyword);
}

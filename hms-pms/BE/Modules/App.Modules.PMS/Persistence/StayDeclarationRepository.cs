using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IStayDeclarationRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// Chỉ có hai truy vấn đếm (theo phòng — #11; khách theo quốc tịch — #36); module sở hữu thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public partial class StayDeclarationRepository : HotelScopedRepository<StayDeclaration, IStayDeclarationRepository>, IStayDeclarationRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public StayDeclarationRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>RoomId</c> có chỉ mục <c>IX_StayDeclaration_RoomId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); hàng <c>RoomId</c> NULL bị loại.</remarks>
    public async Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.RoomId != null && ids.Contains(x.RoomId!.Value))
            .CountByKeyAsync(x => x.RoomId!.Value, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đếm TẠI CSDL: câu con lấy Id mới nhất của từng khách rồi GROUP BY <c>NationalityId</c> (kết quả tối đa bằng số quốc tịch, không nạp hồ sơ lên máy chủ). Cách chọn hồ sơ khi một khách có nhiều quốc tịch là [AI-PROPOSED] (PRD §9).</remarks>
    public async Task<List<StayGuestNationalityCount>> CountCurrentGuestsByNationalityAsync(CancellationToken ct = default)
    {
        var live = (await ScopedQueryAsync(ct)).AsNoTracking()
            .Where(x => x.CustomerId != null && !x.IsObsolete && !x.IsPersonalDataCleared);
        var latestIds = live.GroupBy(x => x.CustomerId).Select(g => g.Max(x => x.Id));

        var rows = await live.Where(x => latestIds.Contains(x.Id))
            .GroupBy(x => x.NationalityId)
            .Select(g => new { NationalityId = g.Key, GuestCount = g.Count() })
            .ToListAsync(ct);
        return rows.Select(x => new StayGuestNationalityCount(x.NationalityId, x.GuestCount)).ToList();
    }
}

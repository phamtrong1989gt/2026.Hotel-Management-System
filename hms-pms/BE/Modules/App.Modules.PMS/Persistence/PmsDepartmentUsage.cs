using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Modules.Category.Application;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bản cài <see cref="IDepartmentUsageChecker"/> của module PMS — báo module này có bản ghi nào đang tham chiếu đơn vị (<c>adm.Department</c>) hay không, để <c>DepartmentService</c> chặn xóa đơn vị còn được dùng.
/// Lõi chỉ nhận MỘT bản cài → mọi bảng của PMS có cột trỏ tới đơn vị phải được thêm vào ĐÂY. Hiện có MỘT nguồn: <c>Hotel.DepartmentMappingId</c> = <c>adm.Department.Id</c> (module Hotel #7, A-83) — đơn vị đang gắn một khách sạn thì KHÔNG xoá được
/// (xoá đơn vị là làm khách sạn mồ côi và <c>IHotelResolver</c> trả <c>null</c>) [AI-PROPOSED: PRD Hotel §10 «PmsDepartmentUsage»].
/// <para>Đọc bằng <see cref="HotelLookupDbContext"/> RIÊNG (qua <c>IDbContextFactory</c>) — cùng cách với <see cref="HotelResolver"/>; <c>DepartmentService</c> chạy trên context Core nên không dùng chung được <c>OperationalContext</c>.</para>
/// </summary>
public sealed class PmsDepartmentUsage : IDepartmentUsageChecker
{
    /// <summary>Tên loại bản ghi hiện trong màn «Chi tiết đơn vị» (<c>DepartmentUsageItem.Kind</c>).</summary>
    private const string UsageKind = "Hotel";

    /// <summary>Vai trò của đơn vị trong bản ghi đó (<c>DepartmentUsageItem.Role</c>).</summary>
    private const string UsageRole = "Đơn vị của khách sạn";

    private readonly IDbContextFactory<HotelLookupDbContext> _factory;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ kiểm. Tham số: <paramref name="factory"/> — nhà máy context RIÊNG của module Hotel. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="factory">Nhà máy <see cref="HotelLookupDbContext"/>.</param>
    public PmsDepartmentUsage(IDbContextFactory<HotelLookupDbContext> factory)
    {
        _factory = factory;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đơn vị nào đang là <c>Hotel.DepartmentMappingId</c> của một khách sạn (kể cả Ngừng sử dụng — khách sạn không bao giờ bị xoá, R-02-01-36) thì đang được dùng. [Side-effect] Một lần đọc CSDL, không ghi.</remarks>
    public async Task<HashSet<int>> GetUsedDepartmentIdsAsync(List<int> departmentIds)
    {
        if (departmentIds.Count == 0) return [];
        await using var db = await _factory.CreateDbContextAsync();
        var used = await db.Set<Hotel>().AsNoTracking()
            .Where(x => departmentIds.Contains(x.DepartmentMappingId))
            .Select(x => x.DepartmentMappingId)
            .ToListAsync();
        return used.ToHashSet();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ trả mục có Count &gt; 0 (theo hợp đồng của lõi): một mục «Hotel» khi đơn vị đang gắn khách sạn. [Side-effect] Một lần đọc CSDL, không ghi.</remarks>
    public async Task<List<DepartmentUsageItem>> GetUsageAsync(int departmentId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var count = await db.Set<Hotel>().AsNoTracking().CountAsync(x => x.DepartmentMappingId == departmentId);
        return count > 0 ? [new DepartmentUsageItem(UsageKind, UsageRole, count)] : [];
    }
}

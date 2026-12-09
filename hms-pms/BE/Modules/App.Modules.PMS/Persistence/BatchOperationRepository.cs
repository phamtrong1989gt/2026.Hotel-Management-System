using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IBatchOperationRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / đóng dấu / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// Phần khoá hàng TX-12 của buồng phòng (<see cref="IHousekeepingRowLock"/>) ở <c>BatchOperationRepository.Locks.cs</c> — cùng DbContext / giao dịch.
/// </summary>
public partial class BatchOperationRepository : HotelScopedRepository<BatchOperation, IBatchOperationRepository>, IBatchOperationRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public BatchOperationRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request ⇒ cùng mã ở khách sạn khác KHÔNG thấy); danh sách rỗng vẫn kiểm ngữ cảnh (fail-closed).</remarks>
    public async Task<List<BatchOperation>> GetByRequestIdsAsync(IReadOnlyCollection<string> requestIds, bool tracking, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requestIds);
        var query = await ScopedQueryAsync(ct);
        var ids = requestIds.Distinct(StringComparer.Ordinal).ToList();
        if (ids.Count == 0) return [];
        var filtered = query.Where(x => x.RequestId != null && ids.Contains(x.RequestId));
        return await (tracking ? filtered.AsTracking() : filtered.AsNoTracking()).OrderBy(x => x.Id).ToListAsync(ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Khớp đúng mã gốc hoặc tiền tố «mã#» (lô con k &gt; 1); xuất phát từ <c>ScopedQueryAsync</c>.</remarks>
    public async Task<List<BatchOperation>> GetByRootRequestIdAsync(string rootRequestId, bool tracking, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rootRequestId);
        var query = await ScopedQueryAsync(ct);
        var prefix = rootRequestId + "#";
        var filtered = query.Where(x => x.RequestId == rootRequestId || (x.RequestId != null && x.RequestId.StartsWith(prefix)));
        return await (tracking ? filtered.AsTracking() : filtered.AsNoTracking()).OrderBy(x => x.Id).ToListAsync(ct);
    }
}

using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IPartnerReceiptRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public partial class PartnerReceiptRepository : HotelScopedRepository<PartnerReceipt, IPartnerReceiptRepository>, IPartnerReceiptRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public PartnerReceiptRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) rồi <c>CountByKeyAsync</c> của lõi (một câu GROUP BY trên <c>IX_PartnerReceipt_ServiceId</c>); danh sách Id rỗng ⇒ không truy vấn.</remarks>
    public async Task<Dictionary<int, int>> CountByServiceAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);
        var ids = serviceIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];
        return await query.AsNoTracking().Where(x => ids.Contains(x.ServiceId)).CountByKeyAsync(x => x.ServiceId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request).</remarks>
    public async Task<Dictionary<int, int>> CountByPartnerAsync(IReadOnlyCollection<int> partnerIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(partnerIds);
        var ids = partnerIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);
        if (ids.Count == 0) return [];
        return await query.AsNoTracking().Where(x => ids.Contains(x.PartnerId)).CountByKeyAsync(x => x.PartnerId, ct);
    }
}

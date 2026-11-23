using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ICommandRequestRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / đóng dấu theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public class CommandRequestRepository : HotelScopedRepository<CommandRequest, ICommandRequestRepository>, ICommandRequestRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public CommandRequestRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request ⇒ cùng <c>RequestId</c> ở khách sạn khác KHÔNG thấy); khoá chính tổ hợp nên khớp tối đa MỘT dòng.</remarks>
    public async Task<CommandRequest?> GetByRequestIdAsync(string requestId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requestId);
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        return await query.AsNoTracking().FirstOrDefaultAsync(x => x.RequestId == requestId, ct);
    }
}

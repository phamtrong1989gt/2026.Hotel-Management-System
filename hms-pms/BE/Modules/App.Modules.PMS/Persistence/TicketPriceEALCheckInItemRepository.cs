using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITicketPriceEALCheckInItemRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/> — bảng không có <c>HotelId</c>; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public class TicketPriceEALCheckInItemRepository : RoutedEntityRepository<TicketPriceEALCheckInItem, ITicketPriceEALCheckInItemRepository>, ITicketPriceEALCheckInItemRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public TicketPriceEALCheckInItemRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }
}

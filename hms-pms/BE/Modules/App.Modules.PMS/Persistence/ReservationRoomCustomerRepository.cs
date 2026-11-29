using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IReservationRoomCustomerRepository"/> trên database Operational (<see cref="HotelScopedRepository{T, TRepo}"/> — H1; mặc định đóng ghi hẹp khách sạn mới). MOD-06 bổ sung truy vấn khi sinh (không ghi đè phần đã có).
/// </summary>
public class ReservationRoomCustomerRepository : HotelScopedRepository<ReservationRoomCustomer, IReservationRoomCustomerRepository>, IReservationRoomCustomerRepository
{
    /// <summary>Hàm làm gì: khởi tạo repository trên context Operational. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public ReservationRoomCustomerRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}

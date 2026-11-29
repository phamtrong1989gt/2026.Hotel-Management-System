using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ICustomerChannelConsentRepository"/> trên database Operational (<see cref="HotelScopedRepository{T, TRepo}"/> — H1; mặc định đóng ghi hẹp khách sạn mới).
/// </summary>
public class CustomerChannelConsentRepository : HotelScopedRepository<CustomerChannelConsent, ICustomerChannelConsentRepository>, ICustomerChannelConsentRepository
{
    /// <summary>Hàm làm gì: khởi tạo repository đồng ý trên context Operational. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public CustomerChannelConsentRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}

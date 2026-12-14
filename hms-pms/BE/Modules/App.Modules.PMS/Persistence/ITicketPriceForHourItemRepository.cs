using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TicketPriceForHourItem"/> — mốc giờ của giá theo giờ (MOD-04 · F-04-02). Bảng KHÔNG có <c>HotelId</c> nên đây là repository THƯỜNG (không lọc khách sạn):
/// MỌI nơi gọi phải đã nạp tiêu đề cha bằng <see cref="ITicketPriceForHourRepository"/> (có phạm vi) và chỉ đọc / ghi mốc của tiêu đề đó (R-04-02-20).
/// </summary>
public interface ITicketPriceForHourItemRepository : IEntityBaseRepository<TicketPriceForHourItem>, IRoutedRepository<ITicketPriceForHourItemRepository>
{
}

using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TicketPriceEALCheckInItem"/> — mốc giờ lệch của phụ phí đến sớm / về muộn (MOD-04 · F-04-03). Bảng KHÔNG có <c>HotelId</c> nên đây là repository THƯỜNG (không lọc khách sạn):
/// MỌI nơi gọi phải đã nạp tiêu đề cha bằng <see cref="ITicketPriceEALCheckInRepository"/> (có phạm vi) và chỉ đọc / ghi mốc của tiêu đề đó (R-04-03-21). Module giá theo giờ / đặt phòng chỉ đọc qua cùng cách.
/// </summary>
public interface ITicketPriceEALCheckInItemRepository : IEntityBaseRepository<TicketPriceEALCheckInItem>, IRoutedRepository<ITicketPriceEALCheckInItemRepository>
{
}

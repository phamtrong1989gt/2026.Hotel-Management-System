using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TicketPriceHourSetting"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>; mọi hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> tự lọc theo khách sạn của request).
/// Module phụ phí (#23) chỉ đọc cách chọn mốc (R-04-03-32); module giá theo giờ (#22, chủ bảng) dùng NGUYÊN và thêm hàm riêng khi cần (không ghi đè phần đã có).
/// </summary>
public interface ITicketPriceHourSettingRepository : IEntityBaseRepository<TicketPriceHourSetting>, IRoutedRepository<ITicketPriceHourSettingRepository>
{
}

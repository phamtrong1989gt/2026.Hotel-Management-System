using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="CustomerChannelConsent"/> (khoá tổ hợp, entity THEO KHÁCH SẠN — module Customer #20): hàm chuẩn đã lọc theo khách sạn của request; KHÔNG dùng hàm theo <c>Id</c> (bảng không có cột <c>Id</c>).
/// <see cref="ICrossHotelReadRepository{T}"/>: hai cột và hai bộ lọc đồng ý khi XEM CHỈ ĐỌC khách sạn khác (R-03-03-4/42).
/// </summary>
public interface ICustomerChannelConsentRepository : IEntityBaseRepository<CustomerChannelConsent>, IRoutedRepository<ICustomerChannelConsentRepository>, ICrossHotelReadRepository<CustomerChannelConsent>
{
}

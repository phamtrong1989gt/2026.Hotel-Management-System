using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.HotelScope;

/// <summary>Giao diện repository thử cho <see cref="TestHotelEntity"/> — khai thêm đường đọc chéo tường minh như module cần sao chép sẽ làm, và đường ghi HẸP cho khách sạn mới (H1b) như repository của <c>TaxAndServiceCharge</c> sẽ làm.</summary>
public interface ITestHotelRepository : IEntityBaseRepository<TestHotelEntity>, IRoutedRepository<ITestHotelRepository>, ICrossHotelReadRepository<TestHotelEntity>, ICrossHotelWriteRepository<TestHotelEntity>
{
}

using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.HotelScope;

/// <summary>Giao diện repository thử cho <see cref="TestSoftDeleteEntity"/> (entity có phạm vi + bộ lọc xoá mềm có tên) — đóng vai repository của <c>Warehouse</c> (K77 ghi một dòng Kho chính, H1b).</summary>
public interface ITestSoftDeleteRepository : IEntityBaseRepository<TestSoftDeleteEntity>, IRoutedRepository<ITestSoftDeleteRepository>, ICrossHotelReadRepository<TestSoftDeleteEntity>, ICrossHotelWriteRepository<TestSoftDeleteEntity>
{
}

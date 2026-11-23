using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.HotelScope;

/// <summary>Giao diện repository thử cho <see cref="TestSharedEntity"/> (dạng chung / riêng).</summary>
public interface ITestSharedRepository : IEntityBaseRepository<TestSharedEntity>, IRoutedRepository<ITestSharedRepository>, ICrossHotelReadRepository<TestSharedEntity>
{
}

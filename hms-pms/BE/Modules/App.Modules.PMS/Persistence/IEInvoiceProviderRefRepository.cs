using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="EInvoiceProviderRef"/> (THEO KHÁCH SẠN — H1, A-84): mọi truy vấn lọc theo khách sạn của vai trò; theo Id khách sạn khác ⇒ 403.</summary>
public interface IEInvoiceProviderRefRepository : IEntityBaseRepository<EInvoiceProviderRef>, IRoutedRepository<IEInvoiceProviderRefRepository>
{
}

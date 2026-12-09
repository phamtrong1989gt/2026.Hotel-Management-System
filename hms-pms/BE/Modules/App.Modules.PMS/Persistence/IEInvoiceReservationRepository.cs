using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="EInvoiceReservation"/> (THEO KHÁCH SẠN — H1, A-84): mọi truy vấn lọc theo khách sạn của vai trò; theo Id khách sạn khác ⇒ 403.</summary>
public interface IEInvoiceReservationRepository : IEntityBaseRepository<EInvoiceReservation>, IRoutedRepository<IEInvoiceReservationRepository>
{
}

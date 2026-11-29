using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="EInvoiceTaxRateMap"/> (THEO KHÁCH SẠN); dùng hàm chuẩn, xoá cứng qua <c>Delete</c> (R-09-05-14).</summary>
public interface IEInvoiceTaxRateMapRepository : IEntityBaseRepository<EInvoiceTaxRateMap>, IRoutedRepository<IEInvoiceTaxRateMapRepository>
{
}

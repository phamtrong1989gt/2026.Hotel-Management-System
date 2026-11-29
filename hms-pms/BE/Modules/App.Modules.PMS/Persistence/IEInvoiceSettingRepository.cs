using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="EInvoiceSetting"/> (THEO KHÁCH SẠN): một hàng mỗi khách sạn (R-09-04-27); dùng hàm chuẩn.</summary>
public interface IEInvoiceSettingRepository : IEntityBaseRepository<EInvoiceSetting>, IRoutedRepository<IEInvoiceSettingRepository>
{
}

using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>Một «request» của giàn <see cref="PartnerServiceRig"/>; <see cref="Db"/> = DbContext của request (đọc mốc khoá lạc quan trong test).</summary>
public sealed record PartnerRequest(HotelContext Hotel, PartnerService Service, PartnerImportService Import, ListLogger<PartnerService> ServiceLog, PartnerRepository Repository, IResponseService Response, PartnerDirectory Directory, ProbeOperationalContext Db)
{
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

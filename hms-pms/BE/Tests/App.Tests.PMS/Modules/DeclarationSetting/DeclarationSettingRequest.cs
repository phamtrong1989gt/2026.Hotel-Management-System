using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>Gói MỘT yêu cầu của giàn test cấu hình khai báo: DbContext riêng + dịch vụ đang kiểm.</summary>
/// <param name="Db">DbContext của yêu cầu.</param>
/// <param name="Service">Dịch vụ đang kiểm.</param>
public sealed record DeclarationSettingRequest(OperationalContext Db, DeclarationSettingService Service);

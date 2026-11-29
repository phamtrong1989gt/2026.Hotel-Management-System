using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.NotificationSetting;

/// <summary>Gói MỘT yêu cầu của giàn test tham số gửi thông báo: DbContext riêng + dịch vụ đang kiểm.</summary>
/// <param name="Db">DbContext của yêu cầu.</param>
/// <param name="Service">Dịch vụ đang kiểm.</param>
public sealed record NotificationSettingRequest(OperationalContext Db, NotificationSettingService Service);

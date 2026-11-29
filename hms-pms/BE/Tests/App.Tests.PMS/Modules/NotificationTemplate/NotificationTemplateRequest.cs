using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>Một «request» giả: context, ngữ cảnh khách sạn, dịch vụ mẫu thông báo và log kỹ thuật.</summary>
/// <param name="Db">Context của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn.</param>
/// <param name="Service">Dịch vụ.</param>
/// <param name="ServiceLog">Log kỹ thuật.</param>
public sealed record NotificationTemplateRequest(NotificationTemplateTestContext Db, HotelContext Hotel, NotificationTemplateService Service, ListLogger<NotificationTemplateService> ServiceLog)
{
    /// <summary>Cảnh báo / lỗi đã ghi — dùng khi báo lỗi test.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

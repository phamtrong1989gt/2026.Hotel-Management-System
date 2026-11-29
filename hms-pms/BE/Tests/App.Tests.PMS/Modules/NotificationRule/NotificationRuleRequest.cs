using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>Một «request» giả: ngữ cảnh khách sạn, dịch vụ quy tắc thông báo, bộ dò giao dịch và log kỹ thuật.</summary>
/// <param name="Hotel">Ngữ cảnh khách sạn.</param>
/// <param name="Service">Dịch vụ.</param>
/// <param name="Transaction">Bộ dò giao dịch.</param>
/// <param name="ServiceLog">Log kỹ thuật.</param>
public sealed record NotificationRuleRequest(HotelContext Hotel, NotificationRuleService Service, NotificationRuleTransactionProbe Transaction, ListLogger<NotificationRuleService> ServiceLog)
{
    /// <summary>Cảnh báo / lỗi đã ghi — dùng khi báo lỗi test.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

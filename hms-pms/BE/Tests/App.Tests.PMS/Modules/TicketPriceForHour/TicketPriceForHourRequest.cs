using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Các thành phần của MỘT request giả trong giàn thử giá theo giờ.</summary>
public sealed record TicketPriceForHourRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    TicketPriceForHourService Service,
    TicketPriceForHourItemService Items,
    TicketPriceHourSettingService Settings,
    HourPriceLookup Lookup,
    TicketPriceForHourRecordingPublisher Events,
    ListLogger<TicketPriceForHourService> ServiceLog,
    ListLogger<TicketPriceForHourItemService> ItemLog,
    ListLogger<TicketPriceHourSettingService> SettingLog,
    TicketPriceForHourRepository Repository)
{
    /// <summary>Các cảnh báo / lỗi kỹ thuật dịch vụ đã ghi — đưa vào thông báo khi khẳng định hỏng.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Select(e => (e.Level, e.Message, e.Exception))
        .Concat(ItemLog.Entries.Select(e => (e.Level, e.Message, e.Exception)))
        .Concat(SettingLog.Entries.Select(e => (e.Level, e.Message, e.Exception)))
        .Where(e => e.Level >= LogLevel.Warning)
        .Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message + " " + e.Exception.InnerException?.Message)));
}

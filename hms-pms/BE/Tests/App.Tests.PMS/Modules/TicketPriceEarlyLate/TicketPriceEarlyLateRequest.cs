using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Một request giả của module phụ phí: context + ngữ cảnh khách sạn + hai dịch vụ + dịch vụ tra giá + bộ phát sự kiện + log kỹ thuật.</summary>
/// <param name="Db">OperationalContext thật của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn đã phân giải.</param>
/// <param name="Service">Dịch vụ tiêu đề.</param>
/// <param name="Items">Dịch vụ mốc.</param>
/// <param name="Lookup">Dịch vụ tra phụ phí.</param>
/// <param name="Events">Sự kiện đã phát trong request.</param>
/// <param name="ServiceLog">Log kỹ thuật của dịch vụ tiêu đề.</param>
/// <param name="ItemLog">Log kỹ thuật của dịch vụ mốc.</param>
/// <param name="Repository">Repository tiêu đề có phạm vi.</param>
public sealed record TicketPriceEarlyLateRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    TicketPriceEALCheckInService Service,
    TicketPriceEALCheckInItemService Items,
    EarlyLatePriceLookup Lookup,
    TicketPriceEarlyLateRecordingPublisher Events,
    ListLogger<TicketPriceEALCheckInService> ServiceLog,
    ListLogger<TicketPriceEALCheckInItemService> ItemLog,
    TicketPriceEALCheckInRepository Repository)
{
    /// <summary>Lỗi kỹ thuật đã ghi — đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Select(e => (e.Level, e.Message, e.Exception))
        .Concat(ItemLog.Entries.Select(e => (e.Level, e.Message, e.Exception)))
        .Where(e => e.Level >= LogLevel.Warning)
        .Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message + " " + e.Exception.InnerException?.Message)));
}

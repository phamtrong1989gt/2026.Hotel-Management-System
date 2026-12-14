using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Một «request»: DbContext, ngữ cảnh khách sạn, dịch vụ của màn, tra phụ phí, bên nhận sự kiện và nhật ký kỹ thuật riêng.</summary>
public sealed record TicketPriceEarlyLateRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    TicketPriceEALCheckInService Service,
    EarlyLatePriceLookup Lookup,
    TicketPriceEarlyLateRecordingPublisher Events,
    ListLogger<TicketPriceEALCheckInService> ServiceLog)
{
    /// <summary>Cảnh báo / lỗi kỹ thuật đã ghi — đính vào câu báo khi test đỏ.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries
        .Where(e => e.Level >= LogLevel.Warning)
        .Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message + " " + e.Exception.InnerException?.Message)));
}

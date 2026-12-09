using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>MỘT yêu cầu giả của module Buồng phòng: DbContext + ngữ cảnh khách sạn riêng, dịch vụ, ba bên nhận sự kiện, khoá / sự kiện giả, log kỹ thuật.</summary>
/// <param name="Db">DbContext của yêu cầu.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn (xem <c>Violation</c> cho 403).</param>
/// <param name="Service">Dịch vụ buồng phòng.</param>
/// <param name="CheckedOut">Bên nhận EV-08.</param>
/// <param name="Moved">Bên nhận EV-04.</param>
/// <param name="DayClosed">Bên nhận EV-10.</param>
/// <param name="Lock">Khoá hàng giả.</param>
/// <param name="Events">Bộ phát sự kiện giả.</param>
/// <param name="ServiceLog">Log kỹ thuật của dịch vụ.</param>
/// <param name="CheckOutUndone">Bên nhận EV-27 (K67, A-146).</param>
public sealed record HousekeepingRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    HousekeepingService Service,
    HousekeepingCheckedOutHandler CheckedOut,
    HousekeepingRoomMovedHandler Moved,
    HousekeepingDayClosedHandler DayClosed,
    ScriptedHousekeepingRowLock Lock,
    RecordingHousekeepingEventPublisher Events,
    ListLogger<HousekeepingService> ServiceLog,
    HousekeepingCheckOutUndoneHandler CheckOutUndone)
{
    /// <summary>Lỗi kỹ thuật đã ghi (để thông điệp assert dễ đọc).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

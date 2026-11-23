using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Room;

/// <summary>Gói MỘT yêu cầu của giàn test Phòng: DbContext + ngữ cảnh khách sạn + ba dịch vụ + bộ nhập Excel + bộ ghi sự kiện EV-31 + log của dịch vụ Phòng.</summary>
public sealed record RoomRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    RoomService Service,
    RoomConnectionService Connection,
    RoomAdvancedNoteService Note,
    RoomImportService Import,
    RecordingEventPublisher Events,
    ListLogger<RoomService> ServiceLog)
{
    /// <summary>Các dòng log mức Cảnh báo trở lên của dịch vụ (để in kèm khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

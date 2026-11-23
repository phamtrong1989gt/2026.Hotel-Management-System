using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>Gói MỘT yêu cầu của test khoá phòng: DbContext + ngữ cảnh khách sạn + dịch vụ + bộ phát sự kiện giả + log của dịch vụ.</summary>
public sealed record RoomBlockRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    RoomBlockService Service,
    RecordingBlockEventPublisher Events,
    ListLogger<RoomBlockService> ServiceLog)
{
    /// <summary>Các dòng log mức Cảnh báo trở lên của dịch vụ (để báo lỗi khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

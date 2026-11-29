using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Một «yêu cầu» của người dùng: dịch vụ + ngữ cảnh khách sạn + khoá giả + bộ phát giả + nhật ký thứ tự khoá, dựng trên cùng CSDL SQLite của <see cref="ShiftRig"/>.</summary>
public sealed record ShiftRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    ShiftService Service,
    FakeShiftRowLock Locks,
    RecordingShiftPublisher Events,
    RecordingTransactionExecutor Transaction,
    List<string> Journal,
    ListLogger<ShiftService> ServiceLog)
{
    /// <summary>Lỗi / cảnh báo kỹ thuật của dịch vụ (để thông báo khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

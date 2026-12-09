using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Shift;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>Một «yêu cầu» của người dùng trên dịch vụ #27.</summary>
public sealed record CashRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    ShiftCashMovementService Service,
    FakeShiftRowLock Locks,
    RecordingTransactionExecutor Transaction,
    List<string> Journal,
    ListLogger<ShiftCashMovementService> ServiceLog)
{
    /// <summary>Lỗi / cảnh báo kỹ thuật của dịch vụ (để thông báo khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

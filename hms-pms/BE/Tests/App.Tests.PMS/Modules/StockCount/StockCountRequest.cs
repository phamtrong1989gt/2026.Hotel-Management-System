using App.Modules.PMS.Application;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>Một «request» của giàn <see cref="StockCountRig"/>: dịch vụ kiểm kê, hai khoá giả (chung sổ thứ tự), bộ ghi giao dịch, log.</summary>
public sealed record StockCountRequest(
    ProbeOperationalContext Db,
    StockCountService Service,
    FakeStockRowLock Locks,
    FakeStockCountRowLock CountLock,
    RecordingTransactionExecutor Transaction,
    List<string> Journal,
    ListLogger<StockCountService> ServiceLog)
{
    /// <summary>Cảnh báo / lỗi đã ghi log (để in khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

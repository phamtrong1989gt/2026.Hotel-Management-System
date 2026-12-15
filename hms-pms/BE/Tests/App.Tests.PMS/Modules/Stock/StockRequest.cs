using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>Một «request» của giàn <see cref="StockRig"/>: dịch vụ kho, bên nhận K59, bộ thu vướng và các bộ ghi nhận.</summary>
public sealed record StockRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    StockService Service,
    StockReceiptService Receipts,
    StockFolioSink Sink,
    StockIntegrityCollector Collector,
    FakeStockRowLock Locks,
    RecordingStockPublisher Events,
    RecordingTransactionExecutor Transaction,
    List<string> Journal,
    ListLogger<StockService> ServiceLog,
    ListLogger<StockReceiptService> ReceiptLog)
{
    /// <summary>Cảnh báo / lỗi đã ghi log (để in khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)).Concat(ReceiptLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message))));

    /// <summary>Thực thể giao dịch đã gieo (đọc lại để đưa cho bên nhận như Folio đưa).</summary>
    public App.Modules.PMS.Domain.Transaction Tx(int id) => Db.Set<App.Modules.PMS.Domain.Transaction>().AsNoTracking().Single(x => x.Id == id);

    /// <summary>Các dòng sản phẩm đã gieo của một giao dịch.</summary>
    public List<App.Modules.PMS.Domain.TransactionItem> Items(int transactionId)
        => Db.Set<App.Modules.PMS.Domain.TransactionItem>().AsNoTracking().Where(x => x.TransactionId == transactionId).OrderBy(x => x.Id).ToList();
}

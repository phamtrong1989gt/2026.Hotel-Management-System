using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>Gói MỘT yêu cầu của test chuyển kho: DbContext + ngữ cảnh khách sạn + dịch vụ + khoá giả + bộ phát sự kiện giả + bộ chạy giao dịch ghi mức cô lập + sổ thứ tự khoá + log của dịch vụ.</summary>
public sealed record StockTransferRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    StockTransferService Service,
    FakeStockRowLock Locks,
    RecordingStockPublisher Events,
    RecordingTransactionExecutor Transaction,
    List<string> Journal,
    ListLogger<StockTransferService> ServiceLog)
{
    /// <summary>Các dòng log mức Cảnh báo trở lên của dịch vụ (để báo lỗi khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

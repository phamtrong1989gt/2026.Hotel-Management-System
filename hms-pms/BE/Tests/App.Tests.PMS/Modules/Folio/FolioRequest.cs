using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Một «yêu cầu» của người dùng: dịch vụ Folio + bộ đọc tiền mặt của ca + ngữ cảnh khách sạn + khoá giả + nhật ký thứ tự khoá, dựng trên cùng CSDL SQLite của <see cref="FolioRig"/>.</summary>
public sealed record FolioRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    FolioService Service,
    ITransactionCashReader Cash,
    FakeFolioRowLock Locks,
    RecordingTransactionExecutor Transaction,
    List<string> Journal,
    ListLogger<FolioService> ServiceLog,
    IFolioBalanceView BalanceView,
    IFolioCheckoutGate Gate)
{
    /// <summary>Lỗi / cảnh báo kỹ thuật của dịch vụ (để thông báo khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

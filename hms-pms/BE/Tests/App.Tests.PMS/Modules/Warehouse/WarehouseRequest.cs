using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>Một request giả: context + ngữ cảnh khách sạn + dịch vụ kho + nhật ký kỹ thuật của dịch vụ.</summary>
/// <param name="Db">DbContext (OperationalContext thật) của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn (đã phân giải) — <c>Violation</c> cho biết repository / context đã chặn gì.</param>
/// <param name="Service">Dịch vụ kho cần thử.</param>
/// <param name="ServiceLog">Nhật ký kỹ thuật của dịch vụ.</param>
public sealed record WarehouseRequest(ProbeOperationalContext Db, HotelContext Hotel, WarehouseService Service, ListLogger<WarehouseService> ServiceLog)
{
    /// <summary>Bộ chạy giao dịch của request (bọc bộ chạy THẬT): mức cô lập đã xin + việc «người khác ghi chen» trước giao dịch đầu tiên (A-140 C3).</summary>
    public App.Tests.PMS.Modules.CatalogStamp.CatalogTransactionProbe Transactions { get; init; } = null!;

    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

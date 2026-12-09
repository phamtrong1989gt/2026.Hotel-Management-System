using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using PTCore.Application;
using PTCore.Modules.AuditLog.Application;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Một request giả của <see cref="TaxAndServiceChargeRig"/>: context + ngữ cảnh khách sạn + dịch vụ mức thuế phí + bộ nhập Excel + nhật ký kỹ thuật của dịch vụ.</summary>
/// <param name="Db">DbContext (OperationalContext thật) của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn (đã phân giải) — <c>Violation</c> cho biết repository / context đã chặn gì.</param>
/// <param name="Service">Dịch vụ mức thuế phí cần thử.</param>
/// <param name="Import">Bộ nhập Excel keyed «TaxAndServiceCharge».</param>
/// <param name="ServiceLog">Nhật ký kỹ thuật của dịch vụ.</param>
/// <param name="Repository">Repository mức thuế phí có phạm vi của request (đóng vai <c>IEntityBaseRepository&lt;TaxAndServiceCharge&gt;</c> mà <c>ExportService</c> lấy từ DI).</param>
/// <param name="Response">Bộ dựng phản hồi thật của lõi.</param>
/// <param name="Log">Nhật ký thao tác thật.</param>
public sealed record TaxAndServiceChargeRequest(ProbeOperationalContext Db, HotelContext Hotel, TaxAndServiceChargeService Service, TaxAndServiceChargeImportService Import, ListLogger<TaxAndServiceChargeService> ServiceLog, TaxAndServiceChargeRepository Repository, IResponseService Response, ILogService Log)
{
    /// <summary>Bộ chạy giao dịch của request (bọc bộ chạy THẬT): mức cô lập đã xin + việc «người khác ghi chen» trước giao dịch đầu tiên (A-140 C3).</summary>    public App.Tests.PMS.Modules.CatalogStamp.CatalogTransactionProbe Transactions { get; init; } = null!;
    public App.Tests.PMS.Modules.CatalogStamp.CatalogTransactionProbe Transactions { get; init; } = null!;

    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= Microsoft.Extensions.Logging.LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

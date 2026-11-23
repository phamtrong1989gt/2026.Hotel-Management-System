using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// MỘT request của người dùng ở một khách sạn (xem <see cref="ServiceServiceRig.Request"/>): <c>OperationalContext</c> thật + <c>HotelContext</c> thật + <c>ServiceService</c> + <c>HotelServiceBindingService</c> + <c>ServiceImportService</c>.
/// <see cref="Hotel"/>.Violation là nơi <c>HotelScopeViolationFilter</c> đọc để trả 403 / 400 — test đọc nó để chứng minh «bị chặn vì khách sạn khác».
/// </summary>
public sealed record ServiceRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    ServiceService Service,
    HotelServiceBindingService Binding,
    ServiceImportService Import,
    ListLogger<ServiceService> ServiceLog,
    ListLogger<HotelServiceBindingService> BindingLog)
{
    /// <summary>Nhật ký kỹ thuật mức Cảnh báo trở lên của cả hai dịch vụ — in khi test đỏ để thấy nguyên nhân thật.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message))
        .Concat(BindingLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message))));
}

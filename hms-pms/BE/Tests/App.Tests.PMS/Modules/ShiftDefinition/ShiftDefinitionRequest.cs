using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>Gói MỘT yêu cầu của test danh mục ca: DbContext + ngữ cảnh khách sạn + dịch vụ + bộ nhập Excel + log của dịch vụ.</summary>
public sealed record ShiftDefinitionRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    ShiftDefinitionService Service,
    ShiftDefinitionImportService Import,
    ListLogger<ShiftDefinitionService> ServiceLog)
{
    /// <summary>Các dòng log mức Cảnh báo trở lên của dịch vụ (để báo lỗi khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

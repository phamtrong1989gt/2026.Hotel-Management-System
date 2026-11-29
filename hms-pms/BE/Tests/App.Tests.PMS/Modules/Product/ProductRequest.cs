using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Product;

/// <summary>Một «request» của test: context + ngữ cảnh khách sạn + dịch vụ + bộ nhập Excel.</summary>
public sealed record ProductRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    ProductService Service,
    ProductImportService Import,
    ListLogger<ProductService> ServiceLog)
{
    /// <summary>Các dòng cảnh báo / lỗi kỹ thuật — dán vào thông điệp assert để biết vì sao đỏ.</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}

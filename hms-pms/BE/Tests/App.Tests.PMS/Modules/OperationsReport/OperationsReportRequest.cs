using App.Modules.PMS.Application;
using App.Tests.PMS.HotelScope;
using PTCore.Application;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>Một request của giàn Báo cáo vận hành: dịch vụ THẬT + giả lập xuất Excel / nhật ký lõi + log máy chủ + nhật ký thứ tự gọi (log trước, tệp sau).</summary>
/// <param name="Service">Dịch vụ thật.</param>
/// <param name="Export">Xuất Excel giả.</param>
/// <param name="Log">Nhật ký lõi (bọc bản thật).</param>
/// <param name="ServerLog">Log máy chủ.</param>
/// <param name="Journal">Thứ tự gọi «log» / «export».</param>
public sealed record OperationsReportRequest(OperationsReportService Service, Mock<IExportService> Export, Mock<ILogService> Log, ListLogger<OperationsReportService> ServerLog, List<string> Journal);

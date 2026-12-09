using App.Modules.PMS.Application;
using App.Tests.PMS.HotelScope;
using PTCore.Application;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>Một request của giàn Báo cáo doanh thu: dịch vụ thật + xuất Excel giả + nhật ký (bọc lõi thật) + log máy chủ.</summary>
/// <param name="Service">Dịch vụ thật.</param>
/// <param name="Export">Xuất Excel giả.</param>
/// <param name="Log">Nhật ký lõi (bọc bản thật).</param>
/// <param name="ServerLog">Log máy chủ.</param>
/// <param name="Journal">Thứ tự gọi «log» / «export» (nhật ký PHẢI trước tệp — R-15-01-39).</param>
public sealed record RevenueReportRequest(RevenueReportService Service, Mock<IExportService> Export, Mock<ILogService> Log, ListLogger<RevenueReportService> ServerLog, List<string> Journal);

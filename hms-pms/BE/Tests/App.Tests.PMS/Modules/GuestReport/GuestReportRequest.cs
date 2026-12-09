using App.Modules.PMS.Application;
using App.Tests.PMS.HotelScope;
using PTCore.Application;

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>Một request của giàn test Báo cáo khách: dịch vụ THẬT + giả lập xuất / nhật ký + log máy chủ + nhật ký thứ tự gọi + dòng đã đưa vào tệp Xuất.</summary>
public sealed record GuestReportRequest(GuestReportService Service, Mock<IExportService> Export, Mock<ILogService> Log, ListLogger<GuestReportService> ServerLog, List<string> Journal, List<object> Exported);

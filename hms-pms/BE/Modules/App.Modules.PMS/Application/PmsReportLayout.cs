using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Một «hình» chứng từ của báo cáo hệ thống mà khách sạn được sửa mẫu: MỘT mẫu in + MỘT vị trí in + dữ liệu MẪU cùng hình để dựng bố cục và so với chứng từ thật (<see cref="PmsReportLayoutFit"/>).
/// Báo cáo đổi cột / bảng theo cách xem (Công suất theo ngày / theo loại phòng, Khách đến và đi gom theo đơn…) thì MỖI cách xem là một hình riêng — một mẫu không thể đúng cho hai bộ cột.
/// </summary>
/// <param name="SlotCode">Mã vị trí in.</param>
/// <param name="SlotName">Tên vị trí in hiện ở màn «Thiết kế mẫu».</param>
/// <param name="TemplateCode">Mã mẫu in.</param>
/// <param name="TemplateName">Tên mẫu in hiện ở màn «Thiết kế mẫu».</param>
/// <param name="Sample">Dựng dữ liệu mẫu — cùng hàm dựng với báo cáo thật nên nhãn thông tin, cột bảng, dòng Tổng và số ghi chú đúng như khi xem.</param>
public sealed record PmsReportLayout(string SlotCode, string SlotName, string TemplateCode, string TemplateName, Func<ReportDocument> Sample);

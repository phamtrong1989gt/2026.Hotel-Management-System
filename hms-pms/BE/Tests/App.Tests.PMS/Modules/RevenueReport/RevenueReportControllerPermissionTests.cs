using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// GATE kiến trúc chuẩn của Báo cáo doanh thu (R67 — «mỗi action đúng MỘT quyền»; A-124 DEV CHỐT 5): xem ⇒ Index; hộp chi tiết / bảng giao dịch ⇒ Detail; Xuất ⇒ Export; In ⇒ Print.
/// F-15-11 có hai quyền riêng Reconciliation / ReconciliationExport. KHÔNG Create / Edit / Delete / Import — thêm action không khai ở bảng này ⇒ đỏ (bảng phải khớp script sso-110 — R84).
/// </summary>
public sealed class RevenueReportControllerPermissionTests
{
    [Fact]
    public void BangQuyen_RevenueReport() => ControllerPermissionMap.AssertMatches(typeof(RevenueReportController), new()
    {
        ["GetContext"] = "Index",
        ["GetPartners"] = "Index",
        ["GetClosedDays"] = "Index",
        ["GetOccupancy"] = "Index",
        ["GetAdr"] = "Index",
        ["GetRevpar"] = "Index",
        ["GetServiceRevenue"] = "Index",
        ["GetNightAudit"] = "Index",
        ["GetRevenueBySource"] = "Index",
        ["GetOccupancyDetail"] = "Detail",
        ["GetServiceRevenueDetail"] = "Detail",
        ["GetNightAuditTransactions"] = "Detail",
        ["GetReconciliation"] = "Reconciliation",
        ["ExportReconciliation"] = "ReconciliationExport",
        ["Export"] = "Export",
        ["Print"] = "Print",
        ["PrintPdf"] = "Print",
        ["ViewPdf"] = "Print",
    });
}

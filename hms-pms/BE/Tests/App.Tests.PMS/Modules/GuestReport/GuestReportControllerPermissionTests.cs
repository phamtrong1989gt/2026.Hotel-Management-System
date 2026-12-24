using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>Bảng quyền của controller Báo cáo khách (DEV CHỐT 7; R67 / R73): mỗi action ĐÚNG MỘT quyền trong Index · Detail · Export · Print — khớp api.yaml và sso-114.</summary>
public sealed class GuestReportControllerPermissionTests
{
    [Fact]
    public void BangQuyen_GuestReport() => ControllerPermissionMap.AssertMatches(typeof(GuestReportController), new()
    {
        ["GetContext"] = "Index",
        ["GetPartners"] = "Index",
        ["GetGuestsByNationality"] = "Index",
        ["GetCancelNoShow"] = "Index",
        ["GetStayLength"] = "Index",
        ["GetServiceUsage"] = "Index",
        ["GetGuestPayments"] = "Index",
        ["GetOrders"] = "Index",
        ["GetOrderRows"] = "Index",
        ["GetOrderDetail"] = "Detail",
        ["Export"] = "Export",
        ["Print"] = "Print",
        ["PrintPdf"] = "Print",
    });
}

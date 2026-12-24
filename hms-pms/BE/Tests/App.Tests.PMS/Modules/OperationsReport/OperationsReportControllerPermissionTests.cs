using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// GATE kiến trúc chuẩn của Báo cáo vận hành (R67 — «mỗi action đúng MỘT quyền»; A-128 DEV CHỐT 4): xem ⇒ Index; hộp chi tiết ⇒ Detail; Xuất ⇒ Export; In ⇒ Print.
/// KHÔNG Create / Edit / Delete / Import — thêm action không khai ở bảng này ⇒ đỏ (bảng phải khớp script sso-112 — R84).
/// </summary>
public sealed class OperationsReportControllerPermissionTests
{
    [Fact]
    public void BangQuyen_OperationsReport() => ControllerPermissionMap.AssertMatches(typeof(OperationsReportController), new()
    {
        ["GetContext"] = "Index",
        ["GetPartners"] = "Index",
        ["GetGuestLedger"] = "Index",
        ["GetDeposits"] = "Index",
        ["GetCityLedger"] = "Index",
        ["GetArrivalDeparture"] = "Index",
        ["GetArrivalDepartureRooms"] = "Index",
        ["GetDailyFlash"] = "Index",
        ["GetStock"] = "Index",
        ["GetDashboard"] = "Index",
        ["GetOverview"] = "Index",
        ["GetInternalControl"] = "Index",
        ["GetDepositDetail"] = "Detail",
        ["GetCityLedgerDetail"] = "Detail",
        ["GetStockMovements"] = "Detail",
        ["Export"] = "Export",
        ["Print"] = "Print",
        ["PrintPdf"] = "Print",
    });
}

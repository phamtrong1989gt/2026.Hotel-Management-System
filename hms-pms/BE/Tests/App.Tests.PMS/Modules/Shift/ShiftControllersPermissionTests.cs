using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Bảng quyền của <c>ShiftController</c>: quyền RIÊNG theo tệp luồng §3 (DEV CHỐT 6, A-104); Sửa tiền đầu ca chung <c>Open</c>, Xem chênh lệch chung <c>Close</c> / <c>ForceClose</c> (bài học #28); KHÔNG Export / Import / Delete.</summary>
public sealed class ShiftControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Shift() => ControllerPermissionMap.AssertMatches(typeof(ShiftController), new()
    {
        ["GetCurrent"] = "Index", ["GetCloseSheet"] = "Close", ["GetCashLines"] = "Close",
        ["GetOpenContext"] = "Index",
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                    // hàng chip «Tất cả ca»
        ["GetById"] = "Detail",                 // báo cáo bàn giao ca
        ["SearchTransactions"] = "Detail",
        ["ReportPdf"] = "Detail",               // báo cáo ra PDF: cùng quyền với hộp báo cáo
        ["SearchCloseRequests"] = "Index",
        ["CountCloseRequests"] = "Index",       // hàng chip «Chờ duyệt»
        ["SearchUsers"] = "Index",              // ô lọc «Người dùng» / «Chủ ca»
        ["GetCloseRequestById"] = "Detail",
        ["GetSetting"] = "Index",
        ["Open"] = "Open",                      // K26
        ["EditOpening"] = "Open",
        ["ViewDifference"] = "Close",           // bước một K27
        ["Close"] = "Close",                    // K27
        ["WithdrawClose"] = "WithdrawClose",    // K28
        ["Approve"] = "Approve",                // K29
        ["Reject"] = "Reject",                  // K30
        ["ForceViewDifference"] = "ForceClose",
        ["ForceClose"] = "ForceClose",          // K31
        ["SaveSetting"] = "Edit",               // F-10-06 (R67)
    });
}

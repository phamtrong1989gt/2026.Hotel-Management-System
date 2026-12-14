using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>Bảng quyền của <c>PartnerReceiptController</c> (R67 / R74; R-08-11-53, DEV CHỐT 6, A-115): đọc Index / Detail; K20 Create; K21 Reverse; xuất Excel Export; KHÔNG Edit / Delete / Import (R-08-11-8, R-08-11-52).</summary>
public sealed class PartnerReceiptControllerPermissionTests
{
    [Fact]
    public void BangQuyen_PartnerReceipt() => ControllerPermissionMap.AssertMatches(typeof(PartnerReceiptController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["Export"] = "Export",
        ["ExportReceivables"] = "Export",
        ["GetPartnerDebt"] = "Index",
        ["SearchReceivables"] = "Index",
        ["SearchReceipts"] = "Index",
        ["GetById"] = "Detail",
        ["GetCreateContext"] = "Create",
        ["Create"] = "Create",     // K20
        ["Reverse"] = "Reverse",   // K21
    });
}

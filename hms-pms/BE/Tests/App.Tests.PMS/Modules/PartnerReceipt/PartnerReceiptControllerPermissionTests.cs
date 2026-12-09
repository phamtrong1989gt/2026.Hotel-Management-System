using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>Bảng quyền của <c>PartnerReceiptController</c> (R67 / R74; R-08-11-53, DEV CHỐT 6, A-115): đọc Index / Detail; K20 Create; K21 Reverse; KHÔNG Edit / Delete / Export / Import (R-08-11-8, R-08-11-52, UI-08-11-2).</summary>
public sealed class PartnerReceiptControllerPermissionTests
{
    [Fact]
    public void BangQuyen_PartnerReceipt() => ControllerPermissionMap.AssertMatches(typeof(PartnerReceiptController), new()
    {
        ["SearchPaged"] = "Index",
        ["GetPartnerDebt"] = "Index",
        ["SearchReceivables"] = "Index",
        ["SearchReceipts"] = "Index",
        ["GetById"] = "Detail",
        ["GetCreateContext"] = "Create",
        ["Create"] = "Create",     // K20
        ["Reverse"] = "Reverse",   // K21
    });
}

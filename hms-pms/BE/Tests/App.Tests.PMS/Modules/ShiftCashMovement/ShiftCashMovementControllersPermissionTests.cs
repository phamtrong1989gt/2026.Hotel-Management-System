using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>Bảng quyền của <c>ShiftCashMovementController</c> (R67 / R74; DEV CHỐT 3 / 5, A-112): đọc Index / Detail; ghi quyền RIÊNG theo tệp luồng §3 — Add (K32) · Void (K33) · Confirm (K34) · Reject (K35); KHÔNG Edit / Delete / Export / Import.</summary>
public sealed class ShiftCashMovementControllersPermissionTests
{
    [Fact]
    public void BangQuyen_ShiftCashMovement() => ControllerPermissionMap.AssertMatches(typeof(ShiftCashMovementController), new()
    {
        ["GetContext"] = "Index",
        ["SearchPaged"] = "Index",
        ["SearchPending"] = "Index",
        ["GetById"] = "Detail",
        ["Add"] = "Add",          // K32
        ["Void"] = "Void",        // K33
        ["Confirm"] = "Confirm",  // K34 — quyền riêng, KHÔNG kế thừa Shift/Approve (OQ-M10-022)
        ["Reject"] = "Reject",    // K35
    });
}

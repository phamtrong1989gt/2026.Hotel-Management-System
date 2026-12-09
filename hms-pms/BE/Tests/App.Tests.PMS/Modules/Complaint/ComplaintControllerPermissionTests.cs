using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>Bảng quyền của <c>ComplaintController</c> (R67 / R74; DEV CHỐT 7, A-116): đọc Index / Detail; ghi theo tệp luồng §3 — Create (K51) · Start (K52 + phân công) · Resolve (K53) · Reopen (K54) · Compensate (K55 + gắn / gỡ gắn) · Edit (R67); KHÔNG Delete / Export / Import.</summary>
public sealed class ComplaintControllerPermissionTests
{
    [Fact]
    public void BangQuyen_Complaint() => ControllerPermissionMap.AssertMatches(typeof(ComplaintController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["Summary"] = "Index",
        ["SearchReservations"] = "Index",
        ["GetReservation"] = "Index",
        ["CategoryOptions"] = "Index",
        ["SearchAssignees"] = "Index",
        ["GetById"] = "Detail",
        ["CreateComplaint"] = "Create",            // K51
        ["Edit"] = "Edit",                          // R67
        ["Assign"] = "Start",                       // thao tác con của K52 (A-38)
        ["Start"] = "Start",                        // K52
        ["Resolve"] = "Resolve",                    // K53
        ["Reopen"] = "Reopen",                      // K54
        ["Compensate"] = "Compensate",              // K55
        ["GetCompensationContext"] = "Compensate",
        ["CompensationCandidates"] = "Compensate",
        ["RefundCandidates"] = "Compensate",
        ["LinkCompensation"] = "Compensate",
        ["UnlinkCompensation"] = "Compensate",
        ["LinkRefund"] = "Compensate",
        ["UnlinkRefund"] = "Compensate",
    });
}

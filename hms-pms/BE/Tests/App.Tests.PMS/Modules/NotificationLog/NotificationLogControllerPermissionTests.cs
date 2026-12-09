using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.NotificationLog;

/// <summary>
/// Bảng quyền R67 / R74 của <c>NotificationLogController</c> (module #45; DEV CHỐT 3, A-147): Index (M1 + Count + Catalog) · Detail (M2) · Resend (CẢ hai nút gửi lại — K74) · Schedule (M5) · RunNow (M6) ·
/// Alerts (M7 / M8 + huy hiệu) · MarkSeen. KHÔNG Create / Edit / Delete / Export / Import (R-14-04-4, DEV CHỐT 4).
/// </summary>
public sealed class NotificationLogControllerPermissionTests
{
    [Fact]
    public void BangQuyen_NotificationLog() => ControllerPermissionMap.AssertMatches(typeof(NotificationLogController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["Catalog"] = "Index",
        ["GetById"] = "Detail",
        ["Resend"] = "Resend",          // K74
        ["ResendOther"] = "Resend",     // K74 — một quyền cho hai nút (tệp luồng §3)
        ["GetSchedule"] = "Schedule",
        ["RunNow"] = "RunNow",
        ["SearchAlerts"] = "Alerts",
        ["GetAlert"] = "Alerts",
        ["AlertSummary"] = "Alerts",
        ["MarkSeen"] = "MarkSeen",
    });
}

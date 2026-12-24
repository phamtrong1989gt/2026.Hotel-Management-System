using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// GATE kiến trúc chuẩn của module khai báo lưu trú (#37 — R67 «mỗi action đúng MỘT quyền»; DEV CHỐT 5, A-120): bảy quyền Index · Detail · Export · Confirm · ReportError · Retry · Redeclare.
/// Thêm action không khai ở bảng này ⇒ đỏ. TÁCH khỏi test hành vi.
/// </summary>
public sealed class DeclarationControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Declaration() => ControllerPermissionMap.AssertMatches(typeof(DeclarationController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetOverdueCounts"] = "Index",
        ["GetFilterDefaults"] = "Index",
        ["GetById"] = "Detail",
        ["SearchHistory"] = "Index",
        ["Refresh"] = "Index",
        ["SearchExportable"] = "Index",
        ["SearchExports"] = "Index",
        ["Export"] = "Export",
        ["DownloadExport"] = "Export",
        ["SearchProcessing"] = "Index",
        ["Confirm"] = "Confirm",
        ["ReportError"] = "ReportError",
        ["Retry"] = "Retry",
        ["Redeclare"] = "Redeclare",
        ["SearchOverdue"] = "Index",
        ["SearchPersonalData"] = "Index",
        ["SearchGuestList"] = "Index",
        ["ExportGuestList"] = "Export",
        ["PrintGuestList"] = "Export",
        ["PrintGuestListPdf"] = "Export",
    });
}

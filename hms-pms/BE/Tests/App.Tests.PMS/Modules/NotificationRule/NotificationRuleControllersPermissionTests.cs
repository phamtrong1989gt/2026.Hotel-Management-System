using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>Bảng quyền R67 của <see cref="NotificationRuleController"/> (F-14-02 mục Phạm vi dữ liệu &amp; quyền): Index · Edit · Delete, không quyền riêng cho thêm / danh mục, không Xuất / Nhập.</summary>
public sealed class NotificationRuleControllersPermissionTests
{
    /// <summary>11 action, mỗi action đúng một quyền.</summary>
    [Fact]
    public void BangQuyen_NotificationRule() => ControllerPermissionMap.AssertMatches(typeof(NotificationRuleController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetById"] = "Index",
        ["Catalog"] = "Index",
        ["TemplateOptions"] = "Index",
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["BatchActivate"] = "Edit",
        ["BatchDeactivate"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",
    });
}

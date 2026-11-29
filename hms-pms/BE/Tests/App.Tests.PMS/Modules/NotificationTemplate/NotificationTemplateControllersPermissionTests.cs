using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>Bảng quyền R67 của <see cref="NotificationTemplateController"/> (F-14-01 mục Phạm vi dữ liệu &amp; quyền): Index · Edit · Delete, không quyền riêng cho xem trước / thêm, không Xuất / Nhập.</summary>
public sealed class NotificationTemplateControllersPermissionTests
{
    /// <summary>13 action, mỗi action đúng một quyền.</summary>
    [Fact]
    public void BangQuyen_NotificationTemplate() => ControllerPermissionMap.AssertMatches(typeof(NotificationTemplateController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetById"] = "Index",
        ["Catalog"] = "Index",
        ["Preview"] = "Index",                // xem trước không ghi gì (R-14-01-18)
        ["CountReferences"] = "Index",
        ["CountReferencesBatch"] = "Index",
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",
        ["BatchActivate"] = "Edit",
        ["BatchDeactivate"] = "Edit",
    });
}

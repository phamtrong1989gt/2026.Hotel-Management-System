using System.Reflection;
using App.Modules.PMS.Controllers;
using PTCore.AspNetCore;
using PTCore.Modules.Identity.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="CustomerController"/> (PRD §7, api.yaml): Index = đọc · Create = K68 · Edit = Edit + SaveConsents + ImportTemplate + Import (R-03-03-63) · Delete = K70 · Export = quyền RIÊNG (R-03-03-62)
/// · CreatePartner = quyền thêm đối tác <c>Partner/Edit</c> (R-03-03-55). Thêm endpoint mà quên khai / khai sai mức → đỏ.
/// </summary>
public sealed class CustomerControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Customer() => ControllerPermissionMap.AssertMatches(typeof(CustomerController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["AdvancedSearchPaged"] = "Index",   // hai đường GET dành cho bộ lọc nâng cao (A-243)
        ["AdvancedCount"] = "Index",
        ["GetById"] = "Detail",
        ["SearchHotels"] = "Index",
        ["SearchCareStaff"] = "Index",
        ["SearchGuestClasses"] = "Index",
        ["FindDuplicates"] = "Index",
        ["CountReferences"] = "Index",
        ["GetConsents"] = "Index",
        ["CreateCustomer"] = "Create",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["CreatePartner"] = "Edit",          // của controller Partner — ca dưới
        ["SaveConsents"] = "Edit",
        ["Export"] = "Export",
        ["ImportTemplate"] = "Edit",
        ["Import"] = "Edit",
        // ĐỢT 2 (A-121, tệp luồng §3) — hành động nhạy cảm có tên riêng; lô ẩn danh hoá kế thừa quyền ẩn danh hoá
        ["CheckAnonymize"] = "Anonymize",
        ["Anonymize"] = "Anonymize",
        ["PreviewAnonymizeBatch"] = "Anonymize",
        ["AnonymizeBatch"] = "Anonymize",
        ["RetryAnonymizeBatch"] = "Anonymize",
        ["CheckMerge"] = "Merge",
        ["Merge"] = "Merge",
        ["PreviewCopy"] = "Copy",
        ["Copy"] = "Copy",
    });

    [Fact]
    public void ChiTaoDoiTac_GacBangQuyenCuaModuleDoiTac()
    {
        var overrides = ControllerPermissionMap.Endpoints(typeof(CustomerController))
            .Select(m => (m.Name, Controller: m.GetCustomAttribute<AuthorizePermissionAttribute>()!.Arguments!.OfType<RoleType>().Single().Controller))
            .Where(x => x.Controller != null)
            .ToList();

        overrides.Should().Equal(("CreatePartner", "Partner"));
    }
}

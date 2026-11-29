using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="PartnerController"/> (PRD §7, api.yaml): Index = đọc (SearchPaged · Count · GetById · SearchHotels · SearchGroups · GetDefaultStatus · FindDuplicates · CountReferences · CountReferencesBatch; Index cũng là quyền ĐỌC CHÉO — R-03-02-2)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate + ImportTemplate + Import · Delete = Delete + BatchDelete · Export = quyền RIÊNG. Thêm endpoint mà quên khai / khai sai mức → đỏ.
/// </summary>
public sealed class PartnerControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="PartnerController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_Partner() => ControllerPermissionMap.AssertMatches(typeof(PartnerController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetById"] = "Index",
        ["SearchHotels"] = "Index",
        ["SearchGroups"] = "Index",
        ["GetDefaultStatus"] = "Index",
        ["FindDuplicates"] = "Index",         // đọc đối tác trùng trước khi ghi — dữ liệu người có Index đã thấy [AI-PROPOSED]
        ["CountReferences"] = "Index",
        ["CountReferencesBatch"] = "Index",
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",
        ["BatchActivate"] = "Edit",
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",
        ["ImportTemplate"] = "Edit",
        ["Import"] = "Edit",
    });
}

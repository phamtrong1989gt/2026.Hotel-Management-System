using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="MeasureUnitController"/> (PRD §7): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · CountReferences)
/// · Edit = Create + Edit · Delete = Delete. KHÔNG Export / Import / BatchDelete (UI-01-03-2). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class MeasureUnitControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="MeasureUnitController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_MeasureUnit() => ControllerPermissionMap.AssertMatches(typeof(MeasureUnitController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",             // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",   // đếm tham chiếu — đọc nông, chỉ số đếm (decisions #7, chờ coder chốt Index hay Edit)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
    });
}

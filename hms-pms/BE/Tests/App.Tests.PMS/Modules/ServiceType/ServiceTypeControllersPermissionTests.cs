using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="ServiceTypeController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate + ImportTemplate + Import · Delete = Delete + BatchDelete · Export = Export (quyền RIÊNG, không dùng Index). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class ServiceTypeControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="ServiceTypeController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_ServiceType() => ControllerPermissionMap.AssertMatches(typeof(ServiceTypeController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (điều phối chốt Index — như #3)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho M6 — đọc nông (điều phối chốt Index — như #3)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-02-09-19)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-02-09-18)
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",                // R67: quyền riêng
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit
        ["Import"] = "Edit",
    });
}

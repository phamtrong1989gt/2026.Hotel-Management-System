using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="WarehouseController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate · Delete = Delete + BatchDelete. KHÔNG có Export / ImportTemplate / Import (dev chốt 2026-11-22: không Xuất / Nhập Excel) nên cũng KHÔNG có quyền Export.
/// Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class WarehouseControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="WarehouseController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_Warehouse() => ControllerPermissionMap.AssertMatches(typeof(WarehouseController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (api.yaml [AI-PROPOSED], chờ coder chốt Index hay Edit — Q1)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho M6 — đọc nông (api.yaml [AI-PROPOSED], chờ coder chốt Index hay Edit — Q1)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-02-16-14)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-02-16-13)
        ["BatchDeactivate"] = "Edit",
    });
}

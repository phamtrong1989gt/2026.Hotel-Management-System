using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="FloorController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · GetNextOrder · SearchZones · SearchActiveZones · CountReferences · CountReferencesBatch)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate · Delete = Delete + BatchDelete. KHÔNG có Export / ImportTemplate / Import (dev chốt 2026-11-22: không Xuất / Nhập Excel) — thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class FloorControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="FloorController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_Floor() => ControllerPermissionMap.AssertMatches(typeof(FloorController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",                // R67: GetById nhận Index HOẶC Detail; theo Zone / RoomType dùng Index (api.yaml)
        ["GetNextOrder"] = "Index",           // Thứ tự điền sẵn theo khu vực — đọc nông (api.yaml [AI-PROPOSED])
        ["SearchZones"] = "Index",            // ô lọc Khu vực — đọc nông (api.yaml [AI-PROPOSED])
        ["SearchActiveZones"] = "Index",      // ô chọn Khu vực của hộp Thêm — đọc nông (api.yaml [AI-PROPOSED])
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (api.yaml [AI-PROPOSED], chờ coder chốt Index hay Edit)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho M6 — đọc nông (api.yaml [AI-PROPOSED], chờ coder chốt Index hay Edit)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-02-03-14)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn
        ["BatchDeactivate"] = "Edit",
    });
}

using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="AdvancedNoteController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate · Delete = Delete + BatchDelete. KHÔNG có Export / ImportTemplate / Import và KHÔNG quyền Export (dev chốt 2026-11-22). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class AdvancedNoteControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="AdvancedNoteController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_AdvancedNote() => ControllerPermissionMap.AssertMatches(typeof(AdvancedNoteController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (decisions #10, đã chốt 2026-11-21 ở module trước)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho M6 — đọc nông (decisions #10)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-01-05-22)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-01-05-23)
        ["BatchDeactivate"] = "Edit",
    });
}

using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="RoomTypeController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · GetNextOrder · CountReferences · CountReferencesBatch)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate + ImportTemplate + Import · Delete = Delete + BatchDelete · Export = Export (quyền RIÊNG, không dùng Index). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class RoomTypeControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="RoomTypeController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_RoomType() => ControllerPermissionMap.AssertMatches(typeof(RoomTypeController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",
        ["GetNextOrder"] = "Index",           // Thứ tự điền sẵn — đọc nông (api.yaml [AI-PROPOSED]; điều phối chốt Index)
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (điều phối chốt Index)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho M6 — đọc nông (điều phối chốt Index)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-02-04-13)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-02-04-14)
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",                // R67: quyền riêng (PRD 5.12)
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit (PRD 5.13; khung không có quyền Import riêng — DEVIATION D4)
        ["Import"] = "Edit",
    });
}

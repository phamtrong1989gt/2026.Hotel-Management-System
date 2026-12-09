using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// GATE kiến trúc chuẩn của module Danh mục ca (R67 — «mỗi action đúng MỘT quyền»; prep-prompt «QUYỀN»): bảng quyền của <c>ShiftDefinitionController</c> — Index ×4 · Create · Edit · Deactivate · Reactivate · Export · Edit (ImportTemplate · Import) = 11 endpoint (R35 ≤ 25).
/// KHÔNG có action Xoá / hàng loạt (R-10-09-3; prep-prompt mục 4–5): thêm action không khai ở bảng này ⇒ đỏ. TÁCH khỏi test hành vi.
/// </summary>
public sealed class ShiftDefinitionControllersPermissionTests
{
    [Fact]
    public void BangQuyen_ShiftDefinition() => ControllerPermissionMap.AssertMatches(typeof(ShiftDefinitionController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                              // hàng chip trạng thái — đọc nông
        ["GetById"] = "Index",                            // nạp lại bản ghi mới nhất trước khi mở hộp Sửa
        ["GetNextOrder"] = "Index",                       // Thứ tự điền sẵn của hộp Thêm
        ["CreateShiftDefinition"] = "Create",             // quyền RIÊNG (tên action khác bảng R67: Create ⇒ Edit)
        ["Edit"] = "Edit",
        ["DeactivateShiftDefinition"] = "Deactivate",     // quyền RIÊNG
        ["ReactivateShiftDefinition"] = "Reactivate",     // quyền RIÊNG
        ["Export"] = "Export",                            // R67 — quyền RIÊNG, KHÔNG dùng Index
        ["ImportTemplate"] = "Edit",                      // R67 buộc Import / ImportTemplate ⇒ Edit ở thuộc tính; quyền Create kiểm THÊM trong thân (A-140 — ShiftDefinitionImportPermissionTests)
        ["Import"] = "Edit",
    });
}

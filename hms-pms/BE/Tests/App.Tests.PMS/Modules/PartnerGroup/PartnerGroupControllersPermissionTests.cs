using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="PartnerGroupController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · SearchHotels · CountReferences · CountReferencesBatch; Index cũng là quyền ĐỌC CHÉO khách sạn — R-03-01-2)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate + ImportTemplate + Import · Delete = Delete + BatchDelete · Export = Export (quyền RIÊNG, không dùng Index). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class PartnerGroupControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="PartnerGroupController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_PartnerGroup() => ControllerPermissionMap.AssertMatches(typeof(PartnerGroupController), new()
    {
        ["SearchPaged"] = "Index",            // cũng là quyền đọc chéo khách sạn (R-03-01-2; prep-prompt mục 1)
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",
        ["SearchHotels"] = "Index",           // ô lọc Khách sạn (VW-07) — đọc nông (PRD 5.4)
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (api.yaml [AI-PROPOSED], chờ coder chốt Index hay Edit)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho hộp đếm-trước xoá hàng loạt — đọc nông (api.yaml [AI-PROPOSED])
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-03-01-13)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-03-01-10)
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",                // R67: quyền riêng (PRD 5.13)
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit (PRD 5.14; khung không có quyền Import riêng — DEVIATION D4)
        ["Import"] = "Edit",
    });
}

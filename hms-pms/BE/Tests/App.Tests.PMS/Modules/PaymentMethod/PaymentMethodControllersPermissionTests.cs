using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.PaymentMethod;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="PaymentMethodController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate + ImportTemplate + Import · Delete = Delete + BatchDelete · Export = Export (quyền RIÊNG, không dùng Index). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class PaymentMethodControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="PaymentMethodController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_PaymentMethod() => ControllerPermissionMap.AssertMatches(typeof(PaymentMethodController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (Q2: mặc định (A-81), chờ dev xác nhận; chờ coder chốt Index hay Edit)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho M6 — đọc nông (Q2: mặc định (A-81), chờ dev xác nhận; chờ coder chốt Index hay Edit)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-01-07-21)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-01-07-23)
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",                // R67: quyền riêng (R-01-07-19)
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit (R-01-07-20)
        ["Import"] = "Edit",
    });
}

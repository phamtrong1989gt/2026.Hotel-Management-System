using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.BookingStatus;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67) của <see cref="BookingStatusController"/> (PRD §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = đọc nông (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch)
/// · Edit = Create + Edit + BatchActivate + BatchDeactivate + ImportTemplate + Import · Delete = Delete + BatchDelete · Export = Export (quyền RIÊNG, không dùng Index). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi lộ ở prod.
/// </summary>
public sealed class BookingStatusControllersPermissionTests
{
    /// <summary>Hàm làm gì: đọ toàn bộ endpoint của <see cref="BookingStatusController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh). Trả về: không (xUnit).</summary>
    [Fact]
    public void BangQuyen_BookingStatus() => ControllerPermissionMap.AssertMatches(typeof(BookingStatusController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm (decisions #6, chờ coder chốt Index hay Edit)
        ["CountReferencesBatch"] = "Index",   // đếm tham chiếu theo lô cho M6 — đọc nông (decisions #5, chờ coder chốt Index hay Edit)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-01-04-21)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-01-04-22)
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",                // R67: quyền riêng (R-01-04-18)
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit (R-01-04-19)
        ["Import"] = "Edit",
    });
}

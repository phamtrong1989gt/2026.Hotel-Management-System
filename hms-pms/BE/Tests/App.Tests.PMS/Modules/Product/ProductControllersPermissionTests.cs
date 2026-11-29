using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Product;

/// <summary>R67 — bảng quyền của <see cref="ProductController"/> (khớp api.yaml và script SSO sso-078; DEV CHỐT 2).</summary>
public sealed class ProductControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Product() => ControllerPermissionMap.AssertMatches(typeof(ProductController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetById"] = "Index",
        ["CountReferences"] = "Index",        // đếm tham chiếu — đọc nông, chỉ số đếm
        ["CountReferencesBatch"] = "Index",
        ["SearchServices"] = "Index",         // ô chọn dịch vụ liên kết — đọc nông
        ["SearchUnits"] = "Index",            // ô chọn / ô lọc đơn vị tính của khách sạn (A-97) — đọc nông
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["EditPricing"] = "EditPricing",      // quyền RIÊNG của hành động nhạy cảm (R-02-11-28)
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: xoá hàng loạt dùng quyền xoá đơn
        ["BatchActivate"] = "Edit",
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit (DEV CHỐT 2)
        ["Import"] = "Edit",
    });
}

using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Bảng quyền R67 của <c>TaxAndServiceChargeController</c> (gate kiến trúc chuẩn — tách khỏi test hành vi): mỗi action ĐÚNG MỘT quyền; Import / ImportTemplate = Edit; hàng loạt theo quyền hành động đơn; Export quyền riêng.</summary>
public sealed class TaxAndServiceChargeControllersPermissionTests
{
    [Fact]
    public void BangQuyen_TaxAndServiceCharge() => ControllerPermissionMap.AssertMatches(typeof(TaxAndServiceChargeController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông
        ["GetById"] = "Index",
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["BatchDelete"] = "Delete",           // R67: Delete + BatchDelete ⇒ Delete (R-02-13-10)
        ["BatchActivate"] = "Edit",           // R67 / R53.A: bật / tắt = Edit như bản đơn (R-02-13-9)
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",                // R67: quyền riêng
        ["ImportTemplate"] = "Edit",          // nhập = thêm dòng ⇒ Edit (prep-prompt «Import(=Edit)»; khung không có quyền Import riêng)
        ["Import"] = "Edit",
    });

    [Fact]
    public void SoEndpoint_12_DuoiTran25_KhongCountReferences()
    {
        var endpoints = typeof(TaxAndServiceChargeController).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute), true).Length > 0)
            .Select(m => m.Name)
            .ToList();

        endpoints.Should().HaveCount(12).And.NotContain(["CountReferences", "CountReferencesBatch"], "số tham chiếu luôn 0 (R-02-13-8) — R35 ≤ 25 endpoint");
    }
}

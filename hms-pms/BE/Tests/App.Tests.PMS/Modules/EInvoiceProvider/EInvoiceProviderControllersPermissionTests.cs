using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Bảng quyền R67 của hai controller module hoá đơn điện tử (DEV CHỐT 3).</summary>
public sealed class EInvoiceProviderControllersPermissionTests
{
    [Fact]
    public void BangQuyen_EInvoiceProvider() => ControllerPermissionMap.AssertMatches(typeof(EInvoiceProviderController), new()
    {
        ["GetOverview"] = "Index",
        ["SearchPaged"] = "Index",
        ["GetById"] = "Index",                    // R67 cho GetById = Index (hoặc Detail) — DEV CHỐT 3 không có Detail
        ["GetAdapters"] = "Index",
        ["GetSetting"] = "Index",
        ["CreateEInvoiceProvider"] = "Create",    // quyền RIÊNG (action tên riêng vì bảng R67: Create ⇒ Edit)
        ["Edit"] = "Edit",
        ["EditSetting"] = "EditSetting",
    });

    [Fact]
    public void BangQuyen_EInvoiceTaxRateMap() => ControllerPermissionMap.AssertMatches(typeof(EInvoiceTaxRateMapController), new()
    {
        ["GetOverview"] = "Index",
        ["GetById"] = "Index",
        ["CreateEInvoiceTaxRateMap"] = "Create",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["SeedDefault"] = "SeedDefault",
    });
}

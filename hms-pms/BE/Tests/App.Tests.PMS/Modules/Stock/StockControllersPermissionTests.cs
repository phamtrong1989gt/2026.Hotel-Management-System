using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>Bảng quyền của <see cref="StockController"/> (R67; A-118 DEV CHỐT 4: <c>Stock/Index</c> · <c>Detail</c> · <c>Receive</c>; không Edit / Delete / Export).</summary>
public sealed class StockControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Stock() => ControllerPermissionMap.AssertMatches(typeof(StockController), new()
    {
        ["SearchInventory"] = "Index",
        ["CountInventory"] = "Index",
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetById"] = "Detail",
        ["SearchProducts"] = "Index",
        ["SearchFilterProducts"] = "Index",
        ["GetFormContext"] = "Index",
        ["GetStock"] = "Index",
        ["Receive"] = "Receive",                // K57 — quyền RIÊNG (R-12-03-25)
        ["SearchReconciliation"] = "Index",
        ["GetReconciliationById"] = "Detail",
        ["SearchIntegrity"] = "Index",
    });
}

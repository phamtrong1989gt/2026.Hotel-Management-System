using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>Bảng quyền của <see cref="StockController"/> (R67; A-118 DEV CHỐT 4: <c>Stock/Index</c> · <c>Detail</c>; không Edit / Delete / Export). Quyền <c>Stock/Receive</c> BỎ cùng API cũ (A-197, R-12-03-25): nhập kho nay ở <c>StockReceipt</c>.</summary>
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
        ["GetFilterOptions"] = "Index",
        ["GetFormContext"] = "Index",
        ["SearchReconciliation"] = "Index",
        ["GetReconciliationById"] = "Detail",
        ["SearchIntegrity"] = "Index",
    });
}

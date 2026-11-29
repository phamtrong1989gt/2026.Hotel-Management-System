using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Bảng quyền R67 của controller Giá theo ngày (A-09): COPY_PRICE kế thừa quyền của APPLY (CR-13); không Detail / Export / Import.</summary>
public sealed class TicketPriceForDayControllersPermissionTests
{
    [Fact]
    public void BangQuyen_TicketPriceForDay() => ControllerPermissionMap.AssertMatches(typeof(TicketPriceForDayController), new()
    {
        ["Options"] = "Index",
        ["Grid"] = "Index",
        ["Apply"] = "Edit",
        ["DeletePrices"] = "Delete",
        ["CopyPreview"] = "Edit",
        ["CopyApply"] = "Edit",
    });
}

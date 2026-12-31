using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.ChannelSync;

public sealed class ChannelSyncControllerPermissionTests
{
    [Fact]
    public void BangQuyen_ChannelSync() => ControllerPermissionMap.AssertMatches(typeof(ChannelSyncController), new()
    {
        ["Board"] = "Index",
        ["ReadChannel"] = "Index",
        ["Holds"] = "Index",
        ["Push"] = "Push",
        ["SearchLogs"] = "Index",
        ["LogUsers"] = "Index",
        ["GetLog"] = "Detail",
    });
}

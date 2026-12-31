using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Mỗi action đúng MỘT quyền.</summary>
public sealed class ChannelOrderControllerPermissionTests
{
    [Fact]
    public void BangQuyen_ChannelOrder() => ControllerPermissionMap.AssertMatches(typeof(ChannelOrderController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["GetStatus"] = "Index",
        ["GetById"] = "Detail",
        ["PullNow"] = "Pull",
        ["Retry"] = "Handle",
        ["MarkHandled"] = "Handle",
        ["Ignore"] = "Handle",
        ["ApplyOverbook"] = "Overbook",
    });
}

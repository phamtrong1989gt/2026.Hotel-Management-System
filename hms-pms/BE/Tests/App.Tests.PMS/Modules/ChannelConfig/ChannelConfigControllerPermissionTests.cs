using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Mỗi action đúng MỘT quyền: xem <c>Index</c>, mọi lệnh ghi và gọi Hotel Link <c>Edit</c>.</summary>
public sealed class ChannelConfigControllerPermissionTests
{
    [Fact]
    public void BangQuyen_ChannelConfig() => ControllerPermissionMap.AssertMatches(typeof(ChannelConfigController), new()
    {
        ["Get"] = "Index",
        ["SetActive"] = "Edit",
        ["SaveConnection"] = "Edit",
        ["SaveRoomMap"] = "Edit",
        ["SaveDefaults"] = "Edit",
        ["SaveSchedule"] = "Edit",
        ["TestConnection"] = "Edit",
        ["FetchRoomTypes"] = "Edit",
    });
}

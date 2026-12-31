using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Authorization;
using PTCore.AspNetCore;
using PTCore.Tests.Architecture;
using PTCore.Tests.Modules.Identity;
using System.Reflection;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Cửa webhook là ẩn danh CÓ CHỦ ĐÍCH (R-16-06-2): đúng một action, không gắn quyền.</summary>
[PermissionMapFor(typeof(ChannelWebhookController))]
public sealed class ChannelWebhookControllerPermissionTests
{
    [Fact]
    public void ChannelWebhook_MotAction_AnDanhCoChuDich()
    {
        ControllerPermissionMap.Endpoints(typeof(ChannelWebhookController)).Select(x => x.Name).Should().Equal("Signal");
        typeof(ChannelWebhookController).GetCustomAttribute<AllowAnonymousAttribute>().Should().NotBeNull("Hotel Link không đăng nhập");
        ControllerPermissionMap.Endpoints(typeof(ChannelWebhookController)).Should().OnlyContain(x => x.GetCustomAttribute<AuthorizePermissionAttribute>() == null);
    }
}
